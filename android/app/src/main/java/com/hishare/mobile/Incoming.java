package com.hishare.mobile;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.os.Build;
import android.util.Log;

import java.util.Locale;

/**
 * 「有人要发文件给你」这件事的唯一入口。
 *
 * <p>Rust 侧的接收线程握手完成后会发一条 {@code confirm} 事件，然后阻塞等裁决。
 * 这里负责把这件事变成用户看得见的东西：
 * <ul>
 *   <li>能直接拉起界面就拉 {@link ConfirmActivity}（系统对话框样式）；</li>
 *   <li>同时发一条高优先级通知，带「同意 / 拒绝」两个按钮。
 *       Android 10 起后台启动 Activity 会被系统拦掉，通知是兜底路径。</li>
 * </ul>
 *
 * <p>裁决结果通过 {@link #answer} 回写 Rust。用自增 {@code id} 区分，
 * 避免用户对已经超时的旧弹窗点按钮，把答复串到下一单上。
 */
final class Incoming {
    private static final String TAG = "Incoming";

    /** 接收确认专用渠道：要 IMPORTANCE_HIGH 才会横幅弹出。 */
    static final String CHANNEL_ID = "hishare.confirm";
    private static final int NOTE_BASE = 2000;

    static final String ACTION_ACCEPT = "com.hishare.mobile.CONFIRM_ACCEPT";
    static final String ACTION_REJECT = "com.hishare.mobile.CONFIRM_REJECT";
    static final String EXTRA_ID = "id";
    static final String EXTRA_PEER = "peer";
    static final String EXTRA_COUNT = "count";
    static final String EXTRA_BYTES = "bytes";
    static final String EXTRA_NAME = "name";

    private static int seq = 0;
    private static int pendingId = 0;

    private Incoming() {}

    /**
     * 处理一条 {@code confirm} 事件。格式：{@code peer|count|bytes|name}。
     *
     * <p>在后台泵线程上调用。
     */
    static void offer(Context app, String raw) {
        String[] f = raw.split("\\|", -1);
        String peer = f.length > 0 ? f[0] : "";
        int count = 0;
        long bytes = 0;
        try {
            count = f.length > 1 ? Integer.parseInt(f[1].trim()) : 0;
        } catch (NumberFormatException ignored) {
        }
        try {
            bytes = f.length > 2 ? Long.parseLong(f[2].trim()) : 0;
        } catch (NumberFormatException ignored) {
        }
        String name = f.length > 3 && !f[3].isEmpty() ? f[3] : peer;

        final int id;
        synchronized (Incoming.class) {
            pendingId = ++seq;
            id = pendingId;
        }
        Log.i(TAG, "收到确认请求 #" + id + " " + name + " " + count + " 个文件");

        // 悬浮窗优先：有权限且开关打开时，不管当前在哪个界面都能直接弹确认。
        if (Prefs.overlayConfirm(app) && OverlayPrompt.showIncoming(app, id, name, count, bytes)) {
            Log.i(TAG, "已用全局悬浮窗显示确认 #" + id);
            return;
        }

        // 通知是兜底，先发：即使下面拉界面被系统拦了，用户仍能从这里答复。
        showNotification(app, id, peer, name, count, bytes);

        // 能拉起来就直接弹系统对话框。被拦会抛异常，吞掉即可。
        try {
            Intent i = new Intent(app, ConfirmActivity.class);
            i.setFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_SINGLE_TOP);
            i.putExtra(EXTRA_ID, id);
            i.putExtra(EXTRA_PEER, peer);
            i.putExtra(EXTRA_COUNT, count);
            i.putExtra(EXTRA_BYTES, bytes);
            i.putExtra(EXTRA_NAME, name);
            app.startActivity(i);
        } catch (Exception e) {
            Log.w(TAG, "拉起确认界面失败，只能靠通知", e);
        }
    }

    /**
     * 回写裁决。{@code id} 不是当前等待的那个就丢掉——用户可能点的是旧弹窗。
     */
    static void answer(Context app, int id, boolean accept) {
        synchronized (Incoming.class) {
            if (id != pendingId) {
                Log.i(TAG, "忽略过期答复 #" + id + "（当前 #" + pendingId + "）");
                return;
            }
            pendingId = 0;
        }
        cancelNotification(app, id);
        OverlayPrompt.dismissIncoming(id);
        final boolean ok = accept;
        Thread t = new Thread(() -> {
            try {
                String r = NativeBridge.nativeAnswerIncoming(ok);
                Log.i(TAG, "答复已回写 " + r);
            } catch (Throwable e) {
                Log.w(TAG, "回写答复失败", e);
            }
        }, "hishare-answer");
        t.setDaemon(true);
        t.start();
    }

    /** 当前等待答复的 id，0 表示没有。 */
    static int pendingId() {
        synchronized (Incoming.class) {
            return pendingId;
        }
    }

    static String humanSize(long bytes) {
        if (bytes < 1024) {
            return bytes + " B";
        }
        double kb = bytes / 1024.0;
        if (kb < 1024) {
            return String.format(Locale.US, "%.1f KB", kb);
        }
        double mb = kb / 1024.0;
        if (mb < 1024) {
            return String.format(Locale.US, "%.1f MB", mb);
        }
        return String.format(Locale.US, "%.2f GB", mb / 1024.0);
    }

    private static NotificationManager nm(Context app) {
        return (NotificationManager) app.getSystemService(Context.NOTIFICATION_SERVICE);
    }

    private static void showNotification(
            Context app, int id, String peer, String name, int count, long bytes) {
        try {
            NotificationManager m = nm(app);
            if (m == null) {
                return;
            }
            if (Build.VERSION.SDK_INT >= 26) {
                NotificationChannel ch = new NotificationChannel(
                        CHANNEL_ID, "接收确认", NotificationManager.IMPORTANCE_HIGH);
                ch.setDescription("别人向你发送文件时，用来询问是否接收");
                m.createNotificationChannel(ch);
            }

            Intent open = new Intent(app, ConfirmActivity.class);
            open.setFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_SINGLE_TOP);
            open.putExtra(EXTRA_ID, id);
            open.putExtra(EXTRA_PEER, peer);
            open.putExtra(EXTRA_COUNT, count);
            open.putExtra(EXTRA_BYTES, bytes);
            open.putExtra(EXTRA_NAME, name);

            int flags = PendingIntent.FLAG_UPDATE_CURRENT;
            if (Build.VERSION.SDK_INT >= 23) {
                flags |= PendingIntent.FLAG_IMMUTABLE;
            }
            PendingIntent content = PendingIntent.getActivity(app, id, open, flags);

            Intent yes = new Intent(app, AnswerReceiver.class)
                    .setAction(ACTION_ACCEPT)
                    .putExtra(EXTRA_ID, id);
            Intent no = new Intent(app, AnswerReceiver.class)
                    .setAction(ACTION_REJECT)
                    .putExtra(EXTRA_ID, id);
            PendingIntent piYes = PendingIntent.getBroadcast(app, id * 2, yes, flags);
            PendingIntent piNo = PendingIntent.getBroadcast(app, id * 2 + 1, no, flags);

            Notification.Builder b = Build.VERSION.SDK_INT >= 26
                    ? new Notification.Builder(app, CHANNEL_ID)
                    : new Notification.Builder(app);
            b.setContentTitle(name + " 想发送文件")
                    .setContentText(count + " 个文件 · " + humanSize(bytes))
                    .setSmallIcon(android.R.drawable.stat_sys_download)
                    .setContentIntent(content)
                    .setAutoCancel(true)
                    .setOnlyAlertOnce(true)
                    .setPriority(Notification.PRIORITY_HIGH)
                    .addAction(android.R.drawable.ic_menu_close_clear_cancel, "拒绝", piNo)
                    .addAction(android.R.drawable.ic_menu_save, "同意", piYes);
            m.notify(NOTE_BASE + id, b.build());
        } catch (Exception e) {
            Log.w(TAG, "发确认通知失败", e);
        }
    }

    static void cancelNotification(Context app, int id) {
        try {
            NotificationManager m = nm(app);
            if (m != null) {
                m.cancel(NOTE_BASE + id);
            }
        } catch (Exception ignored) {
        }
    }

    /** 通知上的「同意 / 拒绝」按钮落到这里。 */
    public static final class AnswerReceiver extends BroadcastReceiver {
        @Override
        public void onReceive(Context context, Intent intent) {
            if (intent == null || intent.getAction() == null) {
                return;
            }
            int id = intent.getIntExtra(EXTRA_ID, -1);
            if (id <= 0) {
                return;
            }
            boolean accept = ACTION_ACCEPT.equals(intent.getAction());
            Incoming.answer(context.getApplicationContext(), id, accept);
        }
    }
}
