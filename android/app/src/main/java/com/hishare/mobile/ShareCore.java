package com.hishare.mobile;

import android.app.Application;
import android.content.Context;
import android.net.wifi.WifiManager;
import android.os.Build;
import android.util.Log;

import java.io.File;
import java.net.Inet4Address;
import java.net.InetAddress;
import java.net.NetworkInterface;
import java.util.Collections;
import java.util.List;

/**
 * 进程级单例：负责 native 库的初始化与 WiFi 地址上报。
 *
 * <p>Rust 侧没有 Android 的网卡枚举能力（它只有 Windows 的 `GetIpAddrTable`），
 * 所以每次 WiFi 变化都必须重报一次 IP/掩码，否则发现广播发不出去。
 */
public final class ShareCore {
    private static final String TAG = "ShareCore";

    private static volatile boolean sReady = false;
    private static volatile String sDeviceName = "";
    private static volatile String sIdentity = "";
    private static volatile String sFilesDir = "";

    private ShareCore() {}

    /** 应在 {@link Application#onCreate()} 里调用一次。 */
    public static synchronized void bootstrap(Context context) {
        if (sReady) {
            refreshNics(context);
            return;
        }
        Context app = context.getApplicationContext();
        File files = ReceiveStore.ensureDir(app);
        File home = new File(app.getFilesDir(), "hishare");
        //noinspection ResultOfMethodCallIgnored
        home.mkdirs();

        String name = DeviceName.pick(app);
        String reply;
        try {
            reply = NativeBridge.nativeInit(files.getAbsolutePath(), home.getAbsolutePath(), name);
        } catch (Throwable t) {
            Log.e(TAG, "native 初始化失败", t);
            return;
        }
        Log.i(TAG, "init -> " + reply);
        sDeviceName = name;
        sFilesDir = files.getAbsolutePath();
        try {
            org.json.JSONObject obj = new org.json.JSONObject(reply);
            if (obj.optBoolean("ok")) {
                sIdentity = obj.optString("identity", "");
            }
        } catch (Exception ignored) {
        }

        refreshNics(app);
        // 告诉对端我们是手机，否则鸿蒙端的「华为分享」会画成电脑图标。
        NativeBridge.nativeSetDeviceType(DEVICE_TYPE_PHONE);
        NativeBridge.nativeStartDiscovery();
        NativeBridge.nativeStartReceive();
        sReady = true;
    }

    /** 协议里 `type` 字段的取值，见 Rust 侧 `discovery.rs`。 */
    static final int DEVICE_TYPE_PHONE = 14;

    /**
     * 改本机名字并立刻生效。
     *
     * <p>发现线程每轮广播前会重新读一次名字，所以这里不需要重启任何线程；
     * 改完最多 900ms，对端列表里就是新名字。
     *
     * @return 实际生效的名字；失败时返回 null
     */
    public static String rename(Context context, String raw) {
        Context app = context.getApplicationContext();
        String applied = DeviceName.save(app, raw);
        if (!sReady) {
            // native 还没起来（比如首次授权前），名字已经存好了，等 bootstrap 用。
            sDeviceName = applied;
            return applied;
        }
        try {
            String reply = NativeBridge.nativeSetDeviceName(applied);
            org.json.JSONObject obj = new org.json.JSONObject(reply);
            if (!obj.optBoolean("ok")) {
                Log.w(TAG, "改名失败: " + reply);
                return null;
            }
            sDeviceName = obj.optString("deviceName", applied);
            return sDeviceName;
        } catch (Throwable t) {
            Log.e(TAG, "改名失败", t);
            return null;
        }
    }

    /** 「扫描」按钮：让 Rust 立刻广播一遍，不用等下一个 900ms 周期。 */
    public static void requestScan() {
        if (!sReady) {
            return;
        }
        NativeBridge.nativeRequestScan();
    }

    public static boolean isReady() {
        return sReady;
    }

    public static String deviceName() {
        return sDeviceName;
    }

    public static String identity() {
        return sIdentity;
    }

    public static String filesDir() {
        return sFilesDir;
    }

    /**
     * 把本机所有 up 状态的 IPv4 地址报给 Rust。
     *
     * <p>用 {@link NetworkInterface} 而不是 {@code WifiManager}，因为后者在
     * Android 12 上要定位权限，而且拿不到掩码。点分格式直接给 Rust 解析。
     */
    public static void refreshNics(Context context) {
        StringBuilder sb = new StringBuilder();
        try {
            List<NetworkInterface> all = Collections.list(NetworkInterface.getNetworkInterfaces());
            for (NetworkInterface nif : all) {
                if (!nif.isUp() || nif.isLoopback()) {
                    continue;
                }
                for (InetAddress addr : Collections.list(nif.getInetAddresses())) {
                    if (!(addr instanceof Inet4Address) || addr.isLoopbackAddress()) {
                        continue;
                    }
                    int prefix = prefixLength(nif);
                    if (prefix <= 0 || prefix >= 32) {
                        continue;
                    }
                    String mask = prefixToMask(prefix);
                    if (sb.length() > 0) {
                        sb.append(',');
                    }
                    sb.append(addr.getHostAddress()).append('/').append(mask);
                }
            }
        } catch (Exception e) {
            Log.w(TAG, "枚举网卡失败", e);
        }
        String rows = sb.toString();
        Log.i(TAG, "nics -> " + (rows.isEmpty() ? "(无)" : rows));
        NativeBridge.nativeSetNics(rows);
    }

    /**
     * Android 的 {@code InterfaceAddress.getNetworkPrefixLength()} 要 API 30+ 才稳定，
     * 这里对老系统退化到常见家用掩码 /24——发现广播只需要广播地址，/24 够用。
     */
    private static int prefixLength(NetworkInterface nif) {
        try {
            for (java.net.InterfaceAddress ia : nif.getInterfaceAddresses()) {
                if (ia.getAddress() instanceof Inet4Address) {
                    return ia.getNetworkPrefixLength();
                }
            }
        } catch (Exception ignored) {
        }
        return 24;
    }

    private static String prefixToMask(int prefix) {
        int mask = prefix == 0 ? 0 : (0xFFFFFFFF << (32 - prefix));
        return String.format(
                java.util.Locale.US,
                "%d.%d.%d.%d",
                (mask >>> 24) & 0xFF,
                (mask >>> 16) & 0xFF,
                (mask >>> 8) & 0xFF,
                mask & 0xFF);
    }

    /** 关屏或切后台时保持 WiFi 高功率，否则传输会掉到几百 KB/s。 */
    @SuppressWarnings("deprecation")
    public static void holdWifi(Context context, boolean hold) {
        try {
            WifiManager wm = (WifiManager) context.getApplicationContext()
                    .getSystemService(Context.WIFI_SERVICE);
            if (wm == null) {
                return;
            }
            if (Build.VERSION.SDK_INT >= 29) {
                // Android 10 起这个 API 已废弃且无效，交给系统调度，不再强求。
                return;
            }
            wm.createWifiLock(WifiManager.WIFI_MODE_FULL_HIGH_PERF, "hishare:transfer")
                    .setReferenceCounted(false);
        } catch (Exception ignored) {
        }
    }
}

