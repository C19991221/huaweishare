package com.hishare.mobile;

/**
 * Rust 侧的 JNI 入口。所有返回值都是 JSON 字符串（UTF-8）。
 *
 * <p>线程约定：这些都是阻塞调用，除了 {@link #poll()} 之外都必须在工作线程里调，
 * 否则会卡住主线程（发现线程、接收线程都是 Rust 侧常驻的）。
 */
final class NativeBridge {
    static {
        System.loadLibrary("hishare_mobile");
    }

    private NativeBridge() {}

    /** 返回 {"version":..., "arch":...}。 */
    static native String nativeVersion();

    /**
     * 初始化。必须最先调用，且只应调用一次。
     *
     * @param filesDir   接收落盘目录（外部存储里的某个子目录）
     * @param homeDir    应用私有目录，放身份密钥与历史
     * @param deviceName 本机在局域网里显示的名字
     * @return {"ok":true,"deviceName":...,"identity":...,"filesDir":...}
     */
    static native String nativeInit(String filesDir, String homeDir, String deviceName);

    /**
     * 上报本机 WiFi 的 IP/掩码。Rust 侧没有 Android 的网卡枚举能力，
     * 必须由 Java 侧在 WiFi 变化时重新调用，否则广播发不出去。
     *
     * @param rows 形如 "192.168.1.10/255.255.255.0"，多条用逗号分隔
     */
    static native void nativeSetNics(String rows);

    /**
     * 改本机在局域网里显示的名字，立刻生效（发现线程下一轮广播就用新名字）。
     *
     * @return {"ok":true,"deviceName":"..."} 或 {"ok":false,"error":"..."}
     */
    static native String nativeSetDeviceName(String name);

    /**
     * 覆盖对外广播的设备类型：12=电脑 14=手机 17=平板。
     *
     * <p>不调用的话默认是 12（电脑），鸿蒙端的「华为分享」会把我们画成电脑图标。
     */
    static native void nativeSetDeviceType(int kind);

    /** 立刻重新广播一遍，用于「扫描」按钮。 */
    static native void nativeRequestScan();

    /** 起 UDP 发现线程（幂等）。返回 {"ok":true}。 */
    static native String nativeStartDiscovery();

    /** 起 TCP 接收线程（幂等）。返回 {"ok":true}。 */
    static native String nativeStartReceive();

    /** 当前在线设备数组。 */
    static native String nativePeers();

    /**
     * 发送文件。
     *
     * @param paths 换行分隔的绝对路径
     * @return {"ok":true,"files":N} 或 {"ok":false,"error":"..."}
     */
    static native String nativeSend(String host, int port, String paths);

    /**
     * 取走积压事件与状态快照。
     * 返回 {"events":[...], "peers":[...], "active":N}。
     */
    static native String nativePoll();

    static native void nativeCancelSend();

    static native void nativeCancelRecv();

    /**
     * 对「有人要发文件给你」这件事给出裁决。
     *
     * <p>接收线程握手完成后会先发一条 {@code confirm} 事件（格式
     * {@code 对端地址|文件数|总字节|对端名字}），然后阻塞等这个调用。
     * 最多等 30 秒，超时按拒绝处理，对端会收到「对方拒绝了本次分享」。
     *
     * @param accept true 接收，false 拒绝
     */
    static native String nativeAnswerIncoming(boolean accept);

    /** 调试：当前注入的网卡。 */
    static native String nativeNics();
}

