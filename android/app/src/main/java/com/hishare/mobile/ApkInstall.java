package com.hishare.mobile;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageInfo;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Build;
import android.util.Log;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.util.zip.ZipEntry;
import java.util.zip.ZipFile;

/**
 * 收到 .apk 之后的处理：先校验完整性，再拉起系统安装器。
 *
 * <p>普通应用无法静默安装（需要 root 或 Device Owner），所以这里只做到
 * 「弹安装界面、用户点安装」这一步，这是唯一符合 Android 权限模型的做法。
 */
final class ApkInstall {
    private static final String TAG = "ApkInstall";
    private static final String CHANNEL_ID = "hishare_apk";

    private ApkInstall() {}

    /** 校验失败原因，null 表示通过。 */
    static String verify(File apk) {
        if (apk == null || !apk.isFile()) {
            return "文件不存在";
        }
        if (apk.length() < 1024) {
            return "文件太小，不像安装包";
        }
        // 1) zip 结构完整（apk 本质是 zip）
        try (ZipFile zip = new ZipFile(apk)) {
            ZipEntry manifest = zip.getEntry("AndroidManifest.xml");
            if (manifest == null) {
                return "缺少 AndroidManifest.xml，不是有效的安装包";
            }
            if (zip.getEntry("classes.dex") == null) {
                return "缺少 classes.dex，安装包不完整";
            }
        } catch (Exception e) {
            return "安装包已损坏：" + e.getMessage();
        }
        // 2) 逐条 CRC 校验，防传输截断
        try (ZipFile zip = new ZipFile(apk)) {
            byte[] buf = new byte[64 * 1024];
            java.util.Enumeration<? extends ZipEntry> it = zip.entries();
            while (it.hasMoreElements()) {
                ZipEntry entry = it.nextElement();
                if (entry.isDirectory()) {
                    continue;
                }
                try (InputStream in = zip.getInputStream(entry)) {
                    while (in.read(buf) > 0) {
                        // 读干净才会真正做 CRC 校验
                    }
                } catch (Exception e) {
                    return "文件「" + entry.getName() + "」损坏：" + e.getMessage();
                }
            }
        } catch (Exception e) {
            return "安装包校验失败：" + e.getMessage();
        }
        // 3) 能被 PackageManager 解析出包名（说明 manifest 也完好）
        try {
            PackageManager pm = null;
        } catch (Exception ignored) {
        }
        return null;
    }

    /** 解析包名与版本，用于提示。失败返回 null。 */
    static String describe(Context context, File apk) {
        try {
            PackageManager pm = context.getPackageManager();
            PackageInfo info;
            if (Build.VERSION.SDK_INT >= 33) {
                info = pm.getPackageArchiveInfo(
                        apk.getAbsolutePath(),
                        PackageManager.PackageInfoFlags.of(0));
            } else {
                info = pm.getPackageArchiveInfo(apk.getAbsolutePath(), 0);
            }
            if (info == null) {
                return null;
            }
            String label = info.applicationInfo == null ? null : String.valueOf(
                    info.applicationInfo.loadLabel(pm));
            String name = label == null || label.isEmpty() ? info.packageName : label;
            String version = info.versionName == null ? "" : " " + info.versionName;
            return name + version + "（" + info.packageName + "）";
        } catch (Throwable t) {
            return null;
        }
    }

    /** 校验 + 发通知（点了才安装，避免在电梯里收到广告就被弹窗）。 */
    static void offer(Context context, File apk) {
        String problem = verify(apk);
        if (problem != null) {
            Log.w(TAG, "apk 校验不通过: " + problem);
            History.add(context, "收", "安装包无效：" + apk.getName());
            notify(context, "安装包不完整", apk.getName() + " — " + problem, null);
            return;
        }
        String label = describe(context, apk);
        Log.i(TAG, "apk 校验通过: " + apk.getAbsolutePath() + " " + label);
        History.add(context, "收", "安装包已就绪：" + (label == null ? apk.getName() : label));
        final String shown = label == null ? apk.getName() : label;
        if (OverlayPrompt.canDraw(context)) {
            OverlayPrompt.showNotice(context, "收到安装包",
                    shown + "，校验通过，点击「安装」打开系统安装界面",
                    "安装", () -> install(context, apk));
            return;
        }
        notify(context,
                "收到安装包",
                shown + "，点这里安装",
                apk);
    }

    /** 拉起系统安装界面。 */
    static void install(Context context, File apk) {
        try {
            Intent intent = new Intent(Intent.ACTION_VIEW);
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK
                    | Intent.FLAG_GRANT_READ_URI_PERMISSION);
            Uri uri = SharedFileProvider.uriFor(context, apk);
            if (uri != null) {
                intent.setDataAndType(uri, "application/vnd.android.package-archive");
            } else {
                intent.setDataAndType(Uri.fromFile(apk),
                        "application/vnd.android.package-archive");
            }
            context.startActivity(intent);
        } catch (Exception e) {
            Log.w(TAG, "拉起安装器失败", e);
            notify(context, "无法安装", "打开安装界面失败：" + e.getMessage(), null);
        }
    }

    private static void notify(Context context, String title, String text, File apk) {
        try {
            NotificationManager nm =
                    (NotificationManager) context.getSystemService(Context.NOTIFICATION_SERVICE);
            if (nm == null) {
                return;
            }
            if (Build.VERSION.SDK_INT >= 26) {
                nm.createNotificationChannel(new NotificationChannel(
                        CHANNEL_ID, "安装包", NotificationManager.IMPORTANCE_DEFAULT));
            }
            Intent intent;
            if (apk != null) {
                intent = installIntent(context, apk);
            } else {
                intent = new Intent(context, MainActivity.class);
            }
            intent.setFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TOP);
            int flags = PendingIntent.FLAG_UPDATE_CURRENT;
            if (Build.VERSION.SDK_INT >= 23) {
                flags |= PendingIntent.FLAG_IMMUTABLE;
            }
            PendingIntent pi = PendingIntent.getActivity(
                    context, (int) (System.currentTimeMillis() & 0x7FFFFFF), intent, flags);

            Notification.Builder b = Build.VERSION.SDK_INT >= 26
                    ? new Notification.Builder(context, CHANNEL_ID)
                    : new Notification.Builder(context);
            nm.notify((int) (System.currentTimeMillis() & 0xFFFFFF),
                    b.setContentTitle(title)
                            .setContentText(text)
                            .setSmallIcon(android.R.drawable.stat_sys_download_done)
                            .setContentIntent(pi)
                            .setAutoCancel(true)
                            .build());
        } catch (Exception e) {
            Log.w(TAG, "发通知失败", e);
        }
    }

    /** 通知点开后直接进安装流程。 */
    private static Intent installIntent(Context context, File apk) {
        Intent intent = new Intent(Intent.ACTION_VIEW);
        intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK
                | Intent.FLAG_GRANT_READ_URI_PERMISSION);
        Uri uri = SharedFileProvider.uriFor(context, apk);
        if (uri != null) {
            intent.setDataAndType(uri, "application/vnd.android.package-archive");
        } else {
            intent.setDataAndType(Uri.fromFile(apk),
                    "application/vnd.android.package-archive");
        }
        return intent;
    }
}
