package com.hishare.mobile;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.Context;
import android.content.Intent;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;

import java.io.File;
import java.util.ArrayList;
import java.util.List;

/**
 * 后台泵：常驻线程每 500ms 拉一次 native 事件，处理掉不需要界面的部分
 * （落盘文件发布到公共「下载」、写剪贴板、发通知），再把剩下的分发给界面。
 *
 * <p>放在这里而不是 Activity 里，是因为用户收完文件通常就退出界面了，
 * 但文件仍必须被发布到公共目录——那是 App 的核心价值，不能依赖前台。
 */
final class BridgePump {
    private static final String TAG = "BridgePump";
    private static final long INTERVAL_MS = 500;

    interface Listener {
        void onSnapshot(Bridge.Snapshot snap);
    }

    private static final Handler ui = new Handler(Looper.getMainLooper());
    private static volatile boolean started = false;
    private static Listener listener;
    private static int lastUsable = -1;

    private BridgePump() {}

    static synchronized void start(Context context) {
        if (started) {
            return;
        }
        started = true;
        final Context app = context.getApplicationContext();
        Thread t = new Thread(() -> {
            while (true) {
                try {
                    tick(app);
                    Thread.sleep(INTERVAL_MS);
                } catch (InterruptedException e) {
                    return;
                } catch (Throwable t2) {
                    Log.w(TAG, "泵循环异常", t2);
                }
            }
        }, "hishare-pump");
        t.setDaemon(true);
        t.start();
    }

    static void setListener(Listener l) {
        listener = l;
    }

    private static void tick(Context app) {
        if (!ShareCore.isReady()) {
            return;
        }
        Bridge.Snapshot snap = Bridge.poll();
        if (!snap.events.isEmpty()) {
            Log.i(TAG, "events=" + snap.events.size());
        }
        for (Bridge.Event e : snap.events) {
            Log.i(TAG, "event " + e.kind + " " + e.text);
            handle(app, e);
        }

        int usable = 0;
        for (Bridge.Peer p : snap.peers) {
            if (p.online && p.accepts) {
                usable++;
            }
        }
        if (usable != lastUsable) {
            lastUsable = usable;
            StringBuilder sb = new StringBuilder();
            for (Bridge.Peer p : snap.peers) {
                sb.append(p.name).append('@').append(p.host).append(' ');
            }
            Log.i(TAG, "devices=" + usable + " [" + sb.toString().trim() + "]");
        }

        Listener l = listener;
        if (l != null) {
            ui.post(() -> l.onSnapshot(snap));
        }
    }

    /** 不需要界面参与的事件在这里就地处理掉。 */
    private static void handle(Context app, Bridge.Event e) {
        switch (e.kind) {
            case "file":
                publish(app, new File(e.text));
                break;
            case "clipboard":
                setClipboard(app, e.text);
                break;            case "received":
                notify(app, "已接收文件", e.text);
                break;
            case "sent":
                notify(app, "发送完成", e.text);
                History.add(app, "发", e.text);
                break;
            case "request":
                // 「某某要发 N 个文件」属于过程噪声，真正落盘的文件会单独记一条，
                // 记这个只会把记录刷两遍。
                break;
            case "confirm":
                // 有人在等我们答复。用户关掉「接收前先问我」就直接放行，
                // 否则交给 Incoming 去弹窗 + 发通知。
                if (Prefs.confirmReceive(app)) {
                    Incoming.offer(app, e.text);
                } else {
                    Thread t = new Thread(() -> {
                        try {
                            NativeBridge.nativeAnswerIncoming(true);
                        } catch (Throwable t2) {
                            Log.w(TAG, "自动接收回写失败", t2);
                        }
                    }, "hishare-autoaccept");
                    t.setDaemon(true);
                    t.start();
                }
                break;
            default:
                break;
        }
    }

    private static void publish(Context app, File src) {
        boolean ok = ReceiveStore.publish(app, src);
        if (ok) {
            //noinspection ResultOfMethodCallIgnored
            src.delete();
            Log.i(TAG, "已发布到公共下载: " + src.getName());
            try {
                android.media.MediaScannerConnection.scanFile(
                        app,
                        new String[]{new File(ReceiveStore.publicDir(), src.getName()).getAbsolutePath()},
                        null, null);
            } catch (Exception ignored) {
            }
            History.add(app, "收", src.getName());
            maybeInstallApk(app, src.getName());
        } else {
            Log.i(TAG, "留在应用目录: " + src.getAbsolutePath());
            History.add(app, "收", src.getAbsolutePath());
            maybeInstallApk(app, src.getName());
        }
    }

    /**
     * 收到 .apk 后按用户设置决定要不要直接拉起安装器。
     *
     * <p>只做「完整性检查 + 拉起系统安装器」，不做静默安装——那需要 root 或
     * Device Owner，普通手机上做不到，也不该做。
     */
    private static void maybeInstallApk(Context app, String fileName) {
        if (fileName == null || !fileName.toLowerCase(java.util.Locale.US).endsWith(".apk")) {
            return;
        }
        if (!Prefs.apkAutoInstall(app)) {
            return;
        }
        File apk = new File(ReceiveStore.publicDir(), fileName);
        if (!apk.isFile()) {
            apk = new File(fileName);
        }
        ApkInstall.offer(app, apk);
    }

    private static void setClipboard(Context app, String text) {
        try {
            ClipboardManager cm =
                    (ClipboardManager) app.getSystemService(Context.CLIPBOARD_SERVICE);
            if (cm != null) {
                cm.setPrimaryClip(ClipData.newPlainText("华为分享", text));
                Log.i(TAG, "剪贴板已写入 " + text.length() + " 字");
                History.add(app, "剪贴板", text.length() + " 个字符");
            }
        } catch (Exception e) {
            Log.w(TAG, "写剪贴板失败", e);
        }
        if (Prefs.clipboardToFile(app)) {
            saveTextFile(app, text);
        }
    }

    /**
     * 把收到的文字另存一份 .txt 到收件目录。
     *
     * <p>引擎把纯文本直接塞进剪贴板、不落盘，用户过后在文件管理器里找不到，
     * 所以这里补一份文件。剪贴板照旧也写。
     */
    private static void saveTextFile(Context app, String text) {
        try {
            File dir = ReceiveStore.ensureDir(app);
            String stamp = new java.text.SimpleDateFormat("yyyyMMdd-HHmmss", java.util.Locale.US)
                    .format(new java.util.Date());
            String base = "剪贴板-" + stamp;
            File out = new File(dir, base + ".txt");
            int n = 2;
            while (out.exists()) {
                out = new File(dir, base + "-" + n + ".txt");
                n++;
            }
            try (java.io.OutputStreamWriter w = new java.io.OutputStreamWriter(
                    new java.io.FileOutputStream(out), java.nio.charset.StandardCharsets.UTF_8)) {
                w.write(text);
            }
            Log.i(TAG, "文字已存文件 " + out.getAbsolutePath());
            publish(app, out);
        } catch (Exception e) {
            Log.w(TAG, "存文本文件失败", e);
        }
    }

    private static void notify(Context app, String title, String text) {
        try {
            NotificationManager nm =
                    (NotificationManager) app.getSystemService(Context.NOTIFICATION_SERVICE);
            if (nm == null) {
                return;
            }
            if (Build.VERSION.SDK_INT >= 26) {
                NotificationChannel ch = new NotificationChannel(
                        ShareService.CHANNEL_ID, "文件传输", NotificationManager.IMPORTANCE_DEFAULT);
                nm.createNotificationChannel(ch);
            }
            Intent open = new Intent(app, MainActivity.class);
            open.setFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TOP);
            int flags = PendingIntent.FLAG_UPDATE_CURRENT;
            if (Build.VERSION.SDK_INT >= 23) {
                flags |= PendingIntent.FLAG_IMMUTABLE;
            }
            PendingIntent pi = PendingIntent.getActivity(app, 0, open, flags);

            Notification.Builder b = Build.VERSION.SDK_INT >= 26
                    ? new Notification.Builder(app, ShareService.CHANNEL_ID)
                    : new Notification.Builder(app);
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

    /** 供界面读取当前在线设备（不启动泵也能用）。 */
    static List<Bridge.Peer> currentPeers() {
        List<Bridge.Peer> out = Bridge.peers();
        return out instanceof ArrayList ? out : new ArrayList<>(out);
    }
}

