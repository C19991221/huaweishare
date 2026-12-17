package com.hishare.mobile;

import android.content.Context;
import android.content.SharedPreferences;

/** 用户可改的几个开关，统一存在 SharedPreferences 里。 */
final class Prefs {
    private static final String FILE = "hishare";
    private static final String KEY_APK_AUTO_INSTALL = "apk_auto_install";
    private static final String KEY_CLIP_TO_FILE = "clip_to_file";
    private static final String KEY_CONFIRM_RECEIVE = "confirm_receive";
    private static final String KEY_KEEP_ALIVE = "keep_alive";
    private static final String KEY_OVERLAY_CONFIRM = "overlay_confirm";
    private static final String KEY_ROOT_ASKED = "root_asked";
    private static final String KEY_DEFAULT_SEND_HOST = "default_send_host";
    private static final String KEY_DEFAULT_SEND_NAME = "default_send_name";

    private Prefs() {}

    private static SharedPreferences prefs(Context context) {
        return context.getApplicationContext().getSharedPreferences(FILE, Context.MODE_PRIVATE);
    }

    /** 收到 .apk 是否自动拉起安装器。默认开。 */
    static boolean apkAutoInstall(Context context) {
        return prefs(context).getBoolean(KEY_APK_AUTO_INSTALL, true);
    }

    static void setApkAutoInstall(Context context, boolean on) {
        prefs(context).edit().putBoolean(KEY_APK_AUTO_INSTALL, on).apply();
    }

    /** 收到纯文本时是否同时存一份 .txt 到「下载/Huawei Share」。默认开。 */
    static boolean clipboardToFile(Context context) {
        return prefs(context).getBoolean(KEY_CLIP_TO_FILE, true);
    }

    static void setClipboardToFile(Context context, boolean on) {
        prefs(context).edit().putBoolean(KEY_CLIP_TO_FILE, on).apply();
    }

    /**
     * 收到别人的分享时，是否先弹窗问一句再收。默认开。
     *
     * <p>关掉就回到老行为：谁连上就直接收，适合自己电脑固定往这台机器扔东西的场景。
     */
    static boolean confirmReceive(Context context) {
        return prefs(context).getBoolean(KEY_CONFIRM_RECEIVE, true);
    }

    static void setConfirmReceive(Context context, boolean on) {
        prefs(context).edit().putBoolean(KEY_CONFIRM_RECEIVE, on).apply();
    }

    /** 常驻后台：前台服务保活。默认开，关掉就只在打开 App 时运行。 */
    static boolean keepAlive(Context context) {
        return prefs(context).getBoolean(KEY_KEEP_ALIVE, true);
    }

    static void setKeepAlive(Context context, boolean on) {
        prefs(context).edit().putBoolean(KEY_KEEP_ALIVE, on).apply();
    }

    /**
     * 接收确认弹窗是否用悬浮窗显示在所有界面上。
     * 默认开；没有悬浮窗权限时自动退回普通 Activity + 通知。
     */
    static boolean overlayConfirm(Context context) {
        return prefs(context).getBoolean(KEY_OVERLAY_CONFIRM, true);
    }

    static void setOverlayConfirm(Context context, boolean on) {
        prefs(context).edit().putBoolean(KEY_OVERLAY_CONFIRM, on).apply();
    }

    /** 是否已经自动申请过一次 root（避免每次启动都弹授权框）。 */
    static boolean rootAsked(Context context) {
        return prefs(context).getBoolean(KEY_ROOT_ASKED, false);
    }

    static void setRootAsked(Context context, boolean on) {
        prefs(context).edit().putBoolean(KEY_ROOT_ASKED, on).apply();
    }

    /** 默认发送设备的地址；空表示不指定，发送时自动选第一台在线设备。 */
    static String defaultSendHost(Context context) {
        return prefs(context).getString(KEY_DEFAULT_SEND_HOST, "");
    }

    static String defaultSendName(Context context) {
        return prefs(context).getString(KEY_DEFAULT_SEND_NAME, "");
    }

    static void setDefaultSendDevice(Context context, String host, String name) {
        prefs(context).edit()
                .putString(KEY_DEFAULT_SEND_HOST, host == null ? "" : host)
                .putString(KEY_DEFAULT_SEND_NAME, name == null ? "" : name)
                .apply();
    }

    static void clearDefaultSendDevice(Context context) {
        setDefaultSendDevice(context, "", "");
    }
}
