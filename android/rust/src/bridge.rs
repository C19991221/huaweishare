//! JNI 桥：Java `com.hishare.mobile.NativeBridge` 的 native 实现。
//!
//! 全部状态放在 Rust 侧的 `STATE` 里，Java 只持有 JSON 字符串与少数配置项。
//! 调用约定：
//! - `nativeInit(filesDir, homeDir, deviceName)` 必须最先调用一次；
//! - `nativeSetNics("ip/mask,ip/mask")` 在 WiFi 变化时重报，否则广播发不出去；
//! - `nativeStartDiscovery()` / `nativeStartReceive()` 各起一条常驻线程；
//! - `nativePoll()` 由 Java 每 300~500ms 调一次，取走事件 + 当前在线设备快照。

use std::net::Ipv4Addr;
use std::path::PathBuf;
use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::{Arc, Condvar, Mutex, OnceLock};
use std::time::{Duration, Instant};

use jni::objects::{JClass, JString};
use jni::sys::{jint, jstring};
use jni::JNIEnv;
use rsa::RsaPrivateKey;
use serde_json::{json, Value};

use hishare::{channel::Listener, discovery, net, outbound, peers, receive, transmit};

/// 一次 `nativePoll()` 最多带出的事件条数，避免 Java 侧单帧 JSON 过大。
const MAX_EVENTS: usize = 64;

/// 积压事件上限。超过就丢最旧的——宁可丢日志也不让内存无限涨。
const MAX_BACKLOG: usize = 512;

struct State {
    files_dir: PathBuf,
    /// 对端看到的本机名字。用 Mutex 而不是 String：
    /// 用户在设置里改名字之后要立刻生效，发现线程每轮广播都重新读它。
    device_name: Mutex<String>,
    identity: String,
    private: RsaPrivateKey,
    discovery_started: AtomicBool,
    recv_started: AtomicBool,
    events: Mutex<Vec<String>>,
    /// 本次会话的接收裁决。`None` = 还没问用户。
    ///
    /// 握手完成后先把它清成 `None` 再通知 Java，界面弹窗后调
    /// `nativeAnswerIncoming(accept)` 写回 `Some(bool)`；
    /// 没人应答（用户划掉通知 / 进程被杀）就一直等，直到超时按拒绝处理。
    pending_answer: Arc<(Mutex<Option<bool>>, Condvar)>,
}

static STATE: OnceLock<State> = OnceLock::new();

fn state() -> Option<&'static State> {
    STATE.get()
}

/// 当前对外显示的名字。发现线程每轮广播前都会重新取一次。
pub(crate) fn current_name() -> String {
    state()
        .and_then(|st| st.device_name.lock().ok().map(|n| n.clone()))
        .unwrap_or_default()
}

fn json_reply(env: &mut JNIEnv, body: Value) -> jstring {
    env.new_string(body.to_string())
        .map(|s| s.into_raw())
        .unwrap_or(std::ptr::null_mut())
}

fn push_event(kind: &str, text: &str) {
    // 同时写一份到 filesDir/hishare.log，方便用 adb 直接看协议链路，
    // 不依赖 Android 的 logcat（Rust 侧没有 android_logger 依赖）。
    if let Some(st) = state() {
        use std::io::Write;
        let line = format!("{kind}\t{text}\n");
        if let Ok(mut f) = std::fs::OpenOptions::new()
            .create(true)
            .append(true)
            .open(st.files_dir.join("hishare.log"))
        {
            let _ = f.write_all(line.as_bytes());
        }
    }
    let Some(st) = state() else { return };
    let line = json!({ "kind": kind, "text": text }).to_string();
    if let Ok(mut list) = st.events.lock() {
        if list.len() >= MAX_BACKLOG {
            list.remove(0);
        }
        list.push(line);
    }
}

fn take_string(env: &mut JNIEnv, s: &JString) -> String {
    if s.is_null() {
        return String::new();
    }
    env.get_string(s).map(Into::into).unwrap_or_default()
}

/// 把 Java 报上来的 WiFi 地址解析成 `(addr, mask)` 行。
///
/// 期望格式 `"192.168.1.10/255.255.255.0,10.0.0.2/255.0.0.0"`。
/// 解析失败的条目直接跳过：拿不到网卡顶多发现不了设备，不该崩。
fn parse_nic_rows(text: &str) -> Vec<(u32, u32)> {
    let mut out = Vec::new();
    for item in text.split(',') {
        let item = item.trim();
        if item.is_empty() {
            continue;
        }
        let Some((ip, mask)) = item.split_once('/') else { continue };
        let (Ok(ip), Ok(mask)) = (
            ip.trim().parse::<Ipv4Addr>(),
            mask.trim().parse::<Ipv4Addr>(),
        ) else {
            continue;
        };
        // `Nic` 内部用「内存里就是网络字节序」的 u32 表示（与 Windows 的
        // `GetIpAddrTable.dwAddr` 一致），所以这里必须 `from_ne_bytes` 而不是
        // `u32::from(ip)`——后者在小端机上会把 192.168.1.10 变成 10.1.168.192。
        out.push((
            u32::from_ne_bytes(ip.octets()),
            u32::from_ne_bytes(mask.octets()),
        ));
    }
    out
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeVersion(
    mut env: JNIEnv,
    _class: JClass,
) -> jstring {
    json_reply(
        &mut env,
        json!({
            "version": env!("CARGO_PKG_VERSION"),
            "arch": std::env::consts::ARCH,
        }),
    )
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeInit(
    mut env: JNIEnv,
    _class: JClass,
    files_dir: JString,
    home_dir: JString,
    device_name: JString,
) -> jstring {
    let files = take_string(&mut env, &files_dir);
    let home = take_string(&mut env, &home_dir);
    let mut name = take_string(&mut env, &device_name);
    if name.trim().is_empty() {
        name = "Android".to_string();
    }

    let files_path = PathBuf::from(&files);
    let home_path = PathBuf::from(&home);
    let _ = std::fs::create_dir_all(&files_path);
    let _ = std::fs::create_dir_all(&home_path);

    hishare::store::set_home(home_path);
    hishare::config::set_files_dir(files_path.clone());
    hishare::clock::set_local_offset_secs(local_offset_secs());

    let private = match transmit::load_or_create_identity(None) {
        Ok(key) => key,
        Err(e) => return json_reply(&mut env, json!({ "ok": false, "error": e.to_string() })),
    };
    let identity = hishare::crypto::public_der(&private)
        .ok()
        .and_then(|der| hishare::identity_v2(&der).ok())
        .unwrap_or_default();

    // 第二次调用（Activity 重建）无法覆盖 OnceLock，直接复用已有状态。
    let _ = STATE.set(State {
        files_dir: files_path,
        device_name: Mutex::new(name.clone()),
        identity: identity.clone(),
        private,
        discovery_started: AtomicBool::new(false),
        recv_started: AtomicBool::new(false),
        events: Mutex::new(Vec::new()),
        pending_answer: Arc::new((Mutex::new(None), Condvar::new())),
    });

    json_reply(
        &mut env,
        json!({
            "ok": true,
            "deviceName": name,
            "identity": identity,
            "filesDir": files,
        }),
    )
}

/// 系统时区偏移（秒）。走 libc 的 `localtime_r`，拿不到就退化成 UTC。
#[cfg(unix)]
fn local_offset_secs() -> i64 {
    #[repr(C)]
    struct Tm {
        tm_sec: i32,
        tm_min: i32,
        tm_hour: i32,
        tm_mday: i32,
        tm_mon: i32,
        tm_year: i32,
        tm_wday: i32,
        tm_yday: i32,
        tm_isdst: i32,
        tm_gmtoff: i64,
        tm_zone: *const i8,
    }

    extern "C" {
        fn localtime_r(t: *const i64, out: *mut Tm) -> *mut Tm;
    }

    let now = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .map(|d| d.as_secs() as i64)
        .unwrap_or(0);
    // SAFETY: `Tm` 与 bionic 的 `struct tm` 布局一致（arm64 上 long 为 8 字节），
    // 两个指针都指向本栈上的有效对象。
    unsafe {
        let mut tm: Tm = std::mem::zeroed();
        if localtime_r(&now, &mut tm).is_null() {
            return 0;
        }
        tm.tm_gmtoff
    }
}

#[cfg(not(unix))]
fn local_offset_secs() -> i64 {
    0
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeSetNics(
    mut env: JNIEnv,
    _class: JClass,
    rows: JString,
) {
    let text = take_string(&mut env, &rows);
    net::set_injected_nics(&parse_nic_rows(&text));
}

/// 改本机在对端显示的名字，立刻生效（发现线程下一轮广播就用新名字）。
#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeSetDeviceName(
    mut env: JNIEnv,
    _class: JClass,
    name: JString,
) -> jstring {
    let Some(st) = state() else {
        return json_reply(&mut env, json!({ "ok": false, "error": "未初始化" }));
    };
    let mut text = take_string(&mut env, &name).trim().to_string();
    if text.is_empty() {
        return json_reply(&mut env, json!({ "ok": false, "error": "名字不能为空" }));
    }
    // 信标里名字最长 60 字符，超了会被截断，干脆在这里就裁掉。
    text = hishare::clip_chars(&text, 60).to_string();
    if let Ok(mut slot) = st.device_name.lock() {
        *slot = text.clone();
    }
    push_event("info", &format!("设备名已改为 {text}"));
    json_reply(&mut env, json!({ "ok": true, "deviceName": text }))
}

/// 覆盖对外广播的设备类型：12=电脑 14=手机 17=平板。
#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeSetDeviceType(
    _env: JNIEnv,
    _class: JClass,
    kind: jint,
) {
    discovery::set_device_type(kind.max(0) as u32);
}

/// 立刻重新广播一遍（「扫描」按钮用）。
#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeRequestScan(
    _env: JNIEnv,
    _class: JClass,
) {
    discovery::request_scan();
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeStartDiscovery(
    mut env: JNIEnv,
    _class: JClass,
) -> jstring {
    let Some(st) = state() else {
        return json_reply(&mut env, json!({ "ok": false, "error": "未初始化" }));
    };
    if st.discovery_started.swap(true, Ordering::SeqCst) {
        return json_reply(&mut env, json!({ "ok": true, "already": true }));
    }
    let identity = st.identity.clone();
    let name = current_name();
    std::thread::Builder::new()
        .name("hishare-discovery".into())
        .spawn(move || discovery_loop(identity, name))
        .ok();
    json_reply(&mut env, json!({ "ok": true }))
}

/// 兼容旧名：把 `host:port` 里的 host 找对端显示名，找不到就用原串。
fn peer_name(peer: &str) -> String {
    let host = peer.rsplit_once(':').map(|(h, _)| h).unwrap_or(peer);
    peers::name_for_host(host).unwrap_or_else(|| host.to_string())
}

/// 当前正在等谁答复。同一时刻只可能有一条接收会话，所以用一个全局状态就够。
///
/// 暂时只有接收一侧会问用户；发送侧如果想加「对端迟迟不回」的打断提示，
/// 复用一个 `Outgoing` 分支即可。
#[derive(Clone, Copy, PartialEq, Eq)]
enum Watcher {
    Incoming,
}

impl Watcher {
    /// 只用来让编译器和读者都知道：这个参数此刻没有分支依赖。
    fn _unused(self) {}
}

/// 发 `confirm` 事件**之前**调，清掉上一单可能残留的答复。
///
/// 顺序很重要：必须先清再发事件。反过来的话，用户手快在我方进入
/// `wait_for_answer` 之前就点了按钮，那个答复会被这里清掉，然后一直等到超时。
fn reset_answer() {
    if let Some(st) = state() {
        let (lock, _) = &*st.pending_answer;
        if let Ok(mut slot) = lock.lock() {
            *slot = None;
        }
    }
}

/// 等用户在界面上的裁决。
///
/// 返回 `Some(true)` 同意、`Some(false)` 拒绝、`None` 超时。
fn wait_for_answer(_which: Watcher, timeout: Duration) -> Option<bool> {
    let st = state()?;
    let (lock, cv) = &*st.pending_answer;
    let mut slot = lock.lock().ok()?;
    let deadline = Instant::now() + timeout;
    loop {
        if let Some(v) = *slot {
            *slot = None;
            return Some(v);
        }
        let left = deadline.saturating_duration_since(Instant::now());
        if left.is_zero() {
            return None;
        }
        let (guard, _) = cv.wait_timeout(slot, left.min(Duration::from_millis(200))).ok()?;
        slot = guard;
    }
}

/// Java 侧点了「同意 / 拒绝」。
#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeAnswerIncoming(
    mut env: JNIEnv,
    _class: JClass,
    accept: jint,
) -> jstring {
    if let Some(st) = state() {
        let (lock, cv) = &*st.pending_answer;
        if let Ok(mut slot) = lock.lock() {
            *slot = Some(accept != 0);
            cv.notify_all();
        }
    }
    json_reply(&mut env, json!({ "ok": true }))
}

fn discovery_loop(identity: String, name: String) {
    let socket = match discovery::DiscoverySocket::bind() {
        Ok(s) => s,
        Err(e) => {
            push_event("error", &format!("UDP {} 绑定失败：{e}", discovery::PORT));
            return;
        }
    };
    push_event("info", &format!("正在监听 UDP {}", discovery::PORT));

    // 名字可以随时被用户改掉，每轮都重新取，别把入参当成唯一真相。
    let mut name = name;
    let mut lans = net::lans();
    if lans.is_empty() {
        push_event("warn", "还没有 WiFi 地址，暂时无法广播");
    }
    let mut last_broadcast = Instant::now() - Duration::from_secs(10);
    let mut last_query = Instant::now() - Duration::from_secs(60);
    let mut last_answer: Vec<(String, Instant)> = Vec::new();
    let mut seen_hosts: Vec<String> = Vec::new();

    loop {
        let fresh = current_name();
        if !fresh.is_empty() && fresh != name {
            name = fresh;
            // 名字变了要马上广播出去，别等到下一轮 900ms。
            last_broadcast = Instant::now() - Duration::from_secs(10);
            last_query = Instant::now() - Duration::from_secs(60);
        }
        if let Some((host, data)) = socket.recv() {
            let Ok(src) = host.parse::<Ipv4Addr>() else { continue };
            if lans.iter().any(|nic| nic.ip == src) || !discovery::is_discovery_packet(&data) {
                continue;
            }
            if let Ok((peer, confirmable, message_id)) =
                discovery::parse_discovery_beacon(&data, &host, &lans)
            {
                if !peer.id.is_empty() && peer.id == identity {
                    continue;
                }
                if confirmable {
                    let _ = socket.transmit(&host, &discovery::discovery_ack(message_id));
                }
                peers::upsert(
                    &peer.id,
                    &peer.name,
                    &peer.host,
                    peer.port,
                    &peer.kind,
                    peer.accepts,
                );
                if !seen_hosts.iter().any(|h| *h == peer.host) {
                    if seen_hosts.len() >= 32 {
                        seen_hosts.remove(0);
                    }
                    seen_hosts.push(peer.host.clone());
                    push_event("discovered", &peer.name);
                }

                // 同一台最多每 2 秒应答一次，避免互相刷包。
                let due = last_answer
                    .iter()
                    .find(|(h, _)| *h == host)
                    .map(|(_, at)| at.elapsed() >= Duration::from_secs(2))
                    .unwrap_or(true);
                if due {
                    if let Some(slot) = last_answer.iter_mut().find(|(h, _)| *h == host) {
                        slot.1 = Instant::now();
                    } else {
                        if last_answer.len() > 64 {
                            last_answer.remove(0);
                        }
                        last_answer.push((host.clone(), Instant::now()));
                    }
                    if let Some(nic) = lans.iter().find(|nic| nic.contains(src)) {
                        let answer = discovery::discovery_beacon(
                            &nic.ip.to_string(),
                            discovery::PORT,
                            &identity,
                            &name,
                            false,
                        );
                        let _ = socket.transmit(&host, &answer);
                    }
                }
            }
        }

        // 用户点了「扫描」：立刻把广播和查询包都发一遍，并清掉「已发现」缓存，
        // 好让查询包按「一台都没发现」的 1500ms 频率跑起来。
        let scan_now = discovery::take_scan_request();
        if scan_now {
            seen_hosts.clear();
            last_query = Instant::now() - Duration::from_secs(60);
            push_event("info", "手动扫描开始");
        }

        if last_broadcast.elapsed() >= Duration::from_millis(900) || scan_now {
            lans = net::lans();
            for nic in &lans {
                let beacon = discovery::discovery_beacon(
                    &nic.ip.to_string(),
                    discovery::PORT,
                    &identity,
                    &name,
                    true,
                );
                let _ = socket.send(nic.broadcast, &beacon);
            }
            // 一台都没发现时更勤快地发查询包，发现之后就降频。
            let query_every = if seen_hosts.is_empty() {
                Duration::from_millis(1500)
            } else {
                Duration::from_secs(10)
            };
            if last_query.elapsed() >= query_every {
                for nic in &lans {
                    let query = discovery::advertisement_query_harmony(
                        &nic.ip.to_string(),
                        discovery::PORT,
                        &identity,
                        &name,
                    );
                    let _ = socket.send(nic.broadcast, &query);
                }
                last_query = Instant::now();
            }
            last_broadcast = Instant::now();
        }
    }
}

fn peer_json(p: &peers::PeerInfo) -> Value {
    json!({
        "id": p.id,
        "name": p.name,
        "host": p.host,
        "port": p.port,
        "kind": p.kind,
        "online": peers::online(p),
        "accepts": p.accepts,
        "shortId": peers::short_id(&p.id),
        // 距离上次收到它的广播多久了。界面靠这个决定「灰着但留着」还是干脆不显示，
        // 免得关掉电脑半小时后列表里还挂着一台永远不会回的设备。
        "idleMs": p.seen.elapsed().as_millis() as u64,
    })
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativePeers(
    mut env: JNIEnv,
    _class: JClass,
) -> jstring {
    let list: Vec<Value> = peers::snapshot().iter().map(peer_json).collect();
    json_reply(&mut env, Value::Array(list))
}

/// 发送文件；`paths` 用换行分隔绝对路径。立即返回，结果通过 `nativePoll()` 带出。
#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeSend(
    mut env: JNIEnv,
    _class: JClass,
    host: JString,
    port: jint,
    paths: JString,
) -> jstring {
    if state().is_none() {
        return json_reply(&mut env, json!({ "ok": false, "error": "未初始化" }));
    }
    let host = take_string(&mut env, &host);
    let raw = take_string(&mut env, &paths);
    let list: Vec<PathBuf> = raw
        .lines()
        .map(str::trim)
        .filter(|l| !l.is_empty())
        .map(PathBuf::from)
        .collect();
    if list.is_empty() {
        return json_reply(&mut env, json!({ "ok": false, "error": "没有选中文件" }));
    }
    if host.trim().is_empty() || port <= 0 {
        return json_reply(&mut env, json!({ "ok": false, "error": "接收方地址无效" }));
    }

    let count = list.len();
    let target = host.clone();
    push_event("sending", &format!("正在发送 {count} 个文件到 {target}"));

    let name = current_name();
    std::thread::Builder::new()
        .name("hishare-send".into())
        .spawn(move || {
            let log = |line: &str| push_event("log", line);
            match outbound::transmit(&host, port as u16, &list, &name, &log) {
                Ok(report) => push_event(
                    "sent",
                    &format!(
                        "已发送 {} 个文件，{:.1} MB",
                        report.files.len(),
                        report.bytes as f64 / 1048576.0
                    ),
                ),
                Err(e) => push_event("error", &format!("发送失败：{}", e.user_message())),
            }
        })
        .ok();

    json_reply(&mut env, json!({ "ok": true, "files": count }))
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeStartReceive(
    mut env: JNIEnv,
    _class: JClass,
) -> jstring {
    let Some(st) = state() else {
        return json_reply(&mut env, json!({ "ok": false, "error": "未初始化" }));
    };
    if st.recv_started.swap(true, Ordering::SeqCst) {
        return json_reply(&mut env, json!({ "ok": true, "already": true }));
    }
    let private = st.private.clone();
    let dest = st.files_dir.clone();
    let name = current_name();
    std::thread::Builder::new()
        .name("hishare-serve".into())
        .spawn(move || receive_loop(private, dest, name))
        .ok();
    json_reply(&mut env, json!({ "ok": true }))
}

fn receive_loop(private: RsaPrivateKey, dest: PathBuf, name: String) {
    let listener = match Listener::bind("0.0.0.0", discovery::PORT) {
        Ok(l) => l,
        Err(e) => {
            push_event("error", &format!("TCP {} 监听失败：{e}", discovery::PORT));
            return;
        }
    };
    push_event("info", &format!("正在监听 TCP {}", discovery::PORT));
    let _ = std::fs::create_dir_all(&dest);

    loop {
        let mut channel = match listener.accept(Duration::from_secs(3600)) {
            Ok(c) => c,
            Err(_) => continue,
        };
        let peer = channel.peer().to_string();
        let Some(src) = peer
            .split(':')
            .next()
            .and_then(|ip| ip.parse::<Ipv4Addr>().ok())
        else {
            continue;
        };
        if !net::allows(src) {
            push_event("info", &format!("{peer} 不在本机网段，已忽略"));
            continue;
        }

        let key = private.clone();
        let dest = dest.clone();
        let name = name.clone();
        std::thread::Builder::new()
            .name("hishare-recv".into())
            .spawn(move || {
                push_event("incoming", &format!("来自 {peer} 的连接"));
                let mut session = match receive::accept_connection(
                    &mut channel,
                    &key,
                    true,
                    Duration::from_secs(30),
                ) {
                    Ok(s) => s,
                    Err(e) => {
                        push_event("log", &format!("握手失败：{e}"));
                        return;
                    }
                };

                push_event(
                    "request",
                    &format!(
                        "{peer} 要发 {} 个文件，{:.1} MB",
                        session.file_count,
                        session.total_bytes as f64 / 1048576.0
                    ),
                );

                // 问了用户才收。`confirm` 事件带上这个会话的全部信息，
                // Java 侧据此弹系统通知 / 对话框；用户点完调
                // `nativeAnswerIncoming(true/false)` 回来。
                reset_answer();
                push_event(
                    "confirm",
                    &format!(
                        "{}|{}|{}|{}",
                        peer,
                        session.file_count,
                        session.total_bytes,
                        peer_name(&peer),
                    ),
                );
                let answer = wait_for_answer(Watcher::Incoming, Duration::from_secs(30));
                match answer {
                    Some(true) => {
                        session.accepted = true;
                    }
                    Some(false) => {
                        push_event("log", "你拒绝了这次分享");
                        session.accepted = false;
                        let _ = receive::run_session(
                            &session,
                            &mut channel,
                            &dest,
                            &name,
                            Duration::from_secs(5),
                        );
                        return;
                    }
                    None => {
                        push_event("log", "接收确认超时，已按拒绝处理");
                        session.accepted = false;
                        let _ = receive::run_session(
                            &session,
                            &mut channel,
                            &dest,
                            &name,
                            Duration::from_secs(5),
                        );
                        return;
                    }
                }
                receive::record_drained(&mut channel, &session, Vec::new());

                match receive::run_session(
                    &session,
                    &mut channel,
                    &dest,
                    &name,
                    Duration::from_secs(600),
                ) {
                    Ok(result) => {
                        let mut texts = 0usize;
                        for path in &result.saved {
                            // 每落盘一个就报一次绝对路径，Java 侧据此把文件
                            // 发布到公共「下载」目录（分区存储下 native 写不进去）。
                            push_event("file", &path.to_string_lossy());
                            if path
                                .file_name()
                                .map(|n| n.to_string_lossy().eq_ignore_ascii_case("Huawei Share.txt"))
                                .unwrap_or(false)
                            {
                                texts += 1;
                            }
                        }
                        if let Some(text) = receive::take_pending_clipboard() {
                            push_event("clipboard", &text);
                        }
                        // 纯剪贴板传输不落盘，报「收到 0 个文件」会让人以为失败了，
                        // 所以那种情况只说剪贴板。
                        let real_files = result.saved.len().saturating_sub(texts);
                        if real_files > 0 || result.clip.is_none() {
                            push_event(
                                "received",
                                &format!(
                                    "收到 {} 个文件，{:.1} MB",
                                    real_files,
                                    result.bytes as f64 / 1048576.0
                                ),
                            );
                        }
                    }
                    Err(e) => push_event("error", &format!("接收失败：{}", e.user_message())),
                }
            })
            .ok();
    }
}

/// 取走积压事件 + 当前在线设备 + 活跃任务数。Java 每 300~500ms 调一次。
#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativePoll(
    mut env: JNIEnv,
    _class: JClass,
) -> jstring {
    let mut events: Vec<String> = Vec::new();
    if let Some(st) = state() {
        if let Ok(mut list) = st.events.lock() {
            let take = list.len().min(MAX_EVENTS);
            events = list.drain(0..take).collect();
        }
    }
    let list: Vec<Value> = peers::snapshot().iter().map(peer_json).collect();
    json_reply(
        &mut env,
        json!({
            "events": events,
            "peers": Value::Array(list),
            "active": hishare::progress::active(),
        }),
    )
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeCancelSend(
    _env: JNIEnv,
    _class: JClass,
) {
    outbound::request_cancel_send();
}

#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeCancelRecv(
    _env: JNIEnv,
    _class: JClass,
) {
    receive::request_cancel_recv();
}

/// 调试用：当前注入的网卡列表。
#[no_mangle]
pub extern "system" fn Java_com_hishare_mobile_NativeBridge_nativeNics(
    mut env: JNIEnv,
    _class: JClass,
) -> jstring {
    let list: Vec<Value> = net::lans()
        .into_iter()
        .map(|n| {
            json!({
                "ip": n.ip.to_string(),
                "mask": n.mask.to_string(),
                "broadcast": n.broadcast.to_string(),
            })
        })
        .collect();
    json_reply(&mut env, Value::Array(list))
}
