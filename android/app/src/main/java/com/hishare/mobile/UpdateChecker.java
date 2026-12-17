package com.hishare.mobile;

import android.app.Notification;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.net.Uri;
import android.os.Build;
import android.util.Log;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;

/**
 * 版本更新提示：查询 GitHub Release，有新版本时用全局悬浮窗（无悬浮窗权限时用通知）
 * 提示用户，不管当前在哪个界面都能收到。
 */
final class UpdateChecker {
    private static final String TAG = "UpdateChecker";
    private static final String API =
            "https://api.github.com/repos/C19991221/huaweishare/releases/latest";
    private static final String CHANNEL_ID = "hishare_update";
    private static final String PREF = "hishare_update";
    private static final String KEY_NOTIFIED = "notified_version";

    private UpdateChecker() {}

    static String currentVersion(Context context) {
        try {
            String v = context.getPackageManager()
                    .getPackageInfo(context.getPackageName(), 0).versionName;
            return v == null ? "0" : v;
        } catch (Exception e) {
            return "0";
        }
    }

    static void checkAsync(final Context context, final boolean manual, final Callback cb) {
        final Context app = context.getApplicationContext();
        Thread t = new Thread(() -> {
            final Result r = fetch(app);
            if (cb != null) {
                android.os.Handler h = new android.os.Handler(
                        android.os.Looper.getMainLooper());
                h.post(() -> cb.onResult(r, manual));
            }
        }, "hishare-update");
        t.setDaemon(true);
        t.start();
    }

    static final class Result {
        boolean ok = false;
        boolean hasUpdate = false;
        String latest = "";
        String notes = "";
        String url = "";
        String apkUrl = "";
        String error = "";
    }

    private static Result fetch(Context app) {
        Result r = new Result();
        HttpURLConnection conn = null;
        try {
            URL url = new URL(API);
            conn = (HttpURLConnection) url.openConnection();
            conn.setConnectTimeout(8000);
            conn.setReadTimeout(8000);
            conn.setRequestProperty("Accept", "application/vnd.github+json");
            conn.setRequestProperty("User-Agent", "HuaweiShare-Android");
            int code = conn.getResponseCode();
            if (code != 200) {
                r.error = "HTTP " + code;
                return r;
            }
            StringBuilder sb = new StringBuilder();
            try (BufferedReader br = new BufferedReader(
                    new InputStreamReader(conn.getInputStream(), StandardCharsets.UTF_8))) {
                String line;
                while ((line = br.readLine()) != null) {
                    sb.append(line);
                }
            }
            JSONObject o = new JSONObject(sb.toString());
            String tag = o.optString("tag_name", "");
            String latest = tag.startsWith("v") || tag.startsWith("V") ? tag.substring(1) : tag;
            r.latest = latest;
            r.notes = o.optString("body", "");
            r.url = o.optString("html_url", "https://github.com/C19991221/huaweishare/releases");
            JSONArray assets = o.optJSONArray("assets");
            if (assets != null) {
                for (int i = 0; i < assets.length(); i++) {
                    JSONObject a = assets.optJSONObject(i);
                    if (a == null) {
                        continue;
                    }
                    String n = a.optString("name", "");
                    if (n.toLowerCase(java.util.Locale.US).endsWith(".apk")) {
                        r.apkUrl = a.optString("browser_download_url", "");
                        break;
                    }
                }
            }
            r.ok = true;
            r.hasUpdate = compare(latest, currentVersion(app)) > 0;
            return r;
        } catch (Throwable t) {
            r.error = t.getMessage() == null ? t.toString() : t.getMessage();
            return r;
        } finally {
            if (conn != null) {
                conn.disconnect();
            }
        }
    }

    /** 比较点分版本号，a>b 返回正数。 */
    static int compare(String a, String b) {
        String[] pa = a == null ? new String[0] : a.split("[^0-9]");
        String[] pb = b == null ? new String[0] : b.split("[^0-9]");
        int n = Math.max(pa.length, pb.length);
        for (int i = 0; i < n; i++) {
            int x = i < pa.length && !pa[i].isEmpty() ? parseIntSafe(pa[i]) : 0;
            int y = i < pb.length && !pb[i].isEmpty() ? parseIntSafe(pb[i]) : 0;
            if (x != y) {
                return x - y;
            }
        }
        return 0;
    }

    private static int parseIntSafe(String s) {
        try {
            return Integer.parseInt(s);
        } catch (Exception e) {
            return 0;
        }
    }

    /** 有新版本时提示；已在别的入口提示过的同一版本不再重复弹（manual=true 则总是提示）。 */
    static void promptIfNeeded(Context app, Result r, boolean manual) {
        if (!r.ok || !r.hasUpdate) {
            return;
        }
        SharedPreferences sp = app.getSharedPreferences(PREF, Context.MODE_PRIVATE);
        if (!manual && r.latest.equals(sp.getString(KEY_NOTIFIED, ""))) {
            return;
        }
        sp.edit().putString(KEY_NOTIFIED, r.latest).apply();

        final String title = "发现新版本 " + r.latest;
        final String detail = "当前版本 " + currentVersion(app) + "。点击「去下载」打开 GitHub Release 下载新版 APK。";
        final String target = r.apkUrl != null && !r.apkUrl.isEmpty() ? r.apkUrl : r.url;

        if (OverlayPrompt.canDraw(app)) {
            OverlayPrompt.showNotice(app, title, detail, "去下载", () -> {
                try {
                    Intent i = new Intent(Intent.ACTION_VIEW, Uri.parse(target));
                    i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                    app.startActivity(i);
                } catch (Exception e) {
                    Log.w(TAG, "打开下载页失败", e);
                }
            });
            return;
        }
        // 没有悬浮窗权限：发高优先级通知兜底
        try {
            NotificationManager nm =
                    (NotificationManager) app.getSystemService(Context.NOTIFICATION_SERVICE);
            if (nm == null) {
                return;
            }
            if (Build.VERSION.SDK_INT >= 26) {
                NotificationChannel ch = new NotificationChannel(
                        CHANNEL_ID, "版本更新", NotificationManager.IMPORTANCE_HIGH);
                nm.createNotificationChannel(ch);
            }
            Intent i = new Intent(Intent.ACTION_VIEW, Uri.parse(target));
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            int flags = PendingIntent.FLAG_UPDATE_CURRENT;
            if (Build.VERSION.SDK_INT >= 23) {
                flags |= PendingIntent.FLAG_IMMUTABLE;
            }
            PendingIntent pi = PendingIntent.getActivity(app, 0, i, flags);
            Notification.Builder b = Build.VERSION.SDK_INT >= 26
                    ? new Notification.Builder(app, CHANNEL_ID)
                    : new Notification.Builder(app);
            nm.notify(3100, b.setContentTitle(title)
                    .setContentText(detail)
                    .setSmallIcon(android.R.drawable.stat_sys_download)
                    .setContentIntent(pi)
                    .setAutoCancel(true)
                    .build());
        } catch (Exception e) {
            Log.w(TAG, "发更新通知失败", e);
        }
    }

    interface Callback {
        void onResult(Result r, boolean manual);
    }
}
