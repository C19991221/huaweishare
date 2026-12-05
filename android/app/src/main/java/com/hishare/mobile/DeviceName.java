package com.hishare.mobile;

import android.content.Context;
import android.content.SharedPreferences;
import android.os.Build;

/**
 * 本机在局域网里显示的名字。
 *
 * <p>用户在设置里改过的名字存在 SharedPreferences 里；没改过就用设备型号。
 */
final class DeviceName {
    private static final String PREFS = "hishare";
    private static final String KEY = "device_name";

    /** 信标里名字最长 60 字符（Rust 侧也会再裁一次）。 */
    static final int MAX_CHARS = 60;

    private DeviceName() {}

    private static SharedPreferences prefs(Context context) {
        return context.getApplicationContext().getSharedPreferences(PREFS, Context.MODE_PRIVATE);
    }

    /** 当前生效的名字：用户改过就用改的，否则用型号。 */
    static String pick(Context context) {
        String custom = clean(prefs(context).getString(KEY, ""));
        if (!custom.isEmpty()) {
            return clip(custom);
        }
        return defaultName(context);
    }

    /** 保存用户改的名字；传空串等于恢复默认。返回保存后生效的名字。 */
    static String save(Context context, String raw) {
        String value = clean(raw);
        SharedPreferences.Editor editor = prefs(context).edit();
        if (value.isEmpty()) {
            editor.remove(KEY);
        } else {
            editor.putString(KEY, clip(value));
        }
        editor.apply();
        return pick(context);
    }

    /** 用户是否自定义过名字。 */
    static boolean isCustom(Context context) {
        return !clean(prefs(context).getString(KEY, "")).isEmpty();
    }

    /** 出厂默认名字：设备型号。 */
    static String defaultName(Context context) {
        String model = clean(Build.MODEL);
        if (model.isEmpty()) {
            model = clean(Build.PRODUCT);
        }
        if (model.isEmpty()) {
            model = "Android";
        }
        return model;
    }

    private static String clip(String value) {
        if (value.length() <= MAX_CHARS) {
            return value;
        }
        return value.substring(0, MAX_CHARS);
    }

    private static String clean(String raw) {
        if (raw == null) {
            return "";
        }
        return raw.trim().replace('\n', ' ').replace('\r', ' ');
    }
}
