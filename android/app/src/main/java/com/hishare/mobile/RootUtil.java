package com.hishare.mobile;

import android.content.Context;
import android.util.Log;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.util.concurrent.TimeUnit;

/**
 * root 权限探测与申请。
 *
 * <p>有 root 的手机会弹出 Magisk / KernelSU 授权框；没有 root 或用户拒绝时
 * 返回 false，不影响 App 其它功能。拿到 root 后可做静默安装等高级操作。
 */
final class RootUtil {
    private static final String TAG = "RootUtil";
    private static Boolean cached = null;

    /** 常见的 root 套件 su 路径，按顺序尝试（找到能启动的就用，不再试后面的）。 */
    private static final String[] SU_PATHS = {
            "su", "/system/bin/su", "/system/xbin/su", "/sbin/su",
            "/debug_ramdisk/su", "/data/adb/ksu/bin/su"
    };

    private RootUtil() {}

    /** 跑一条 su 命令，成功（exit 0）返回输出，否则返回 null。 */
    static String su(String command) {
        for (String path : SU_PATHS) {
            Process proc;
            try {
                proc = Runtime.getRuntime().exec(new String[]{path, "-c", command});
            } catch (Throwable t) {
                // 这个路径不存在（No such file），试下一个。
                continue;
            }
            // 进程起来了就用这个（哪怕授权被拒），不再挨个路径重复弹授权框。
            return finish(proc);
        }
        return null;
    }

    private static String finish(Process proc) {
        try {
            StringBuilder out = new StringBuilder();
            try (BufferedReader r = new BufferedReader(
                    new InputStreamReader(proc.getInputStream()))) {
                String line;
                while ((line = r.readLine()) != null) {
                    out.append(line).append('\n');
                }
            }
            // 丢弃 stderr，避免管道写满阻塞
            new Thread(() -> {
                try (BufferedReader e = new BufferedReader(
                        new InputStreamReader(proc.getErrorStream()))) {
                    while (e.readLine() != null) { }
                } catch (Exception ignored) {
                }
            }, "hishare-su-drain").start();
            boolean done = proc.waitFor(8, TimeUnit.SECONDS);
            if (!done) {
                proc.destroy();
                return null;
            }
            if (proc.exitValue() == 0) {
                return out.toString().trim();
            }
            return null;
        } catch (Throwable t) {
            Log.w(TAG, "su 执行失败: " + t.getMessage());
            try {
                proc.destroy();
            } catch (Throwable ignored) {
            }
            return null;
        }
    }

    /** 是否已取得 root 权限（会触发一次授权框，需在后台线程调用）。 */
    static boolean hasRoot() {
        String out = su("id");
        boolean ok = out != null && out.contains("uid=0");
        cached = ok;
        return ok;
    }

    /** 读取上次探测结果，null 表示还没探测过。 */
    static Boolean cached() {
        return cached;
    }

    /** 后台线程申请 root，通过回调返回结果（主线程）。 */
    static void requestAsync(final Context context, final Callback cb) {
        Thread t = new Thread(() -> {
            final boolean ok = hasRoot();
            Log.i(TAG, "root 申请结果: " + ok);
            if (cb != null) {
                android.os.Handler h = new android.os.Handler(
                        android.os.Looper.getMainLooper());
                h.post(() -> cb.onResult(ok));
            }
        }, "hishare-root");
        t.setDaemon(true);
        t.start();
    }

    interface Callback {
        void onResult(boolean granted);
    }
}
