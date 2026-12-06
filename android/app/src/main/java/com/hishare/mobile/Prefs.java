package com.hishare.mobile;

import android.content.Context;
import android.content.SharedPreferences;

/** 用户可改的几个开关，统一存在 SharedPreferences 里。 */
final class Prefs {
    private static final String FILE = "hishare";
    private static final String KEY_APK_AUTO_INSTALL = "apk_auto_install";
    private static final String KEY_CLIP_TO_FILE = "clip_to_file";
    private static final String KEY_CONFIRM_RECEIVE = "confirm_receive";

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
}
