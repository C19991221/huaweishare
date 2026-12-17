package com.hishare.mobile;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;
import android.widget.Toast;

import java.util.ArrayList;
import java.util.List;

/**
 * 系统「分享」菜单的落地页：把外部传进来的 URI 落到临时文件，再选设备发送。
 *
 * <p>轻量版不做多设备群发：直接发第一台在线且可接收的设备，失败才让用户选。
 */
public class SendActivity extends Activity {
    private final List<Uri> uris = new ArrayList<>();
    private TextView hint;
    private boolean sendStarted = false;

    private static final int REQ_STORAGE = 2001;

    /**
     * 系统分享一般会给 URI 一个临时读权限，但有少数 ROM / 老 App 不带。
     * 那种情况下读 MediaStore 会 SecurityException，所以补一层运行时权限兜底。
     * Android 13 起媒体读取走细分权限，这里不再申请。
     *
     * @return true 表示已经有权，可以直接发；false 表示弹了框，等回调再发
     */
    private boolean ensureReadPermission() {
        if (android.os.Build.VERSION.SDK_INT >= 33) {
            return true;
        }
        if (android.os.Build.VERSION.SDK_INT < 23) {
            return true;
        }
        // 只有 content:// 才可能需要存储权限：file:// 是我们自己的路径，
        // 读不读得到由文件系统说了算，不该拦着用户去点「允许」。
        boolean need = false;
        for (Uri u : uris) {
            if (u != null && "content".equals(u.getScheme())) {
                need = true;
                break;
            }
        }
        if (!need) {
            return true;
        }
        if (checkSelfPermission(android.Manifest.permission.READ_EXTERNAL_STORAGE)
                == android.content.pm.PackageManager.PERMISSION_GRANTED) {
            return true;
        }
        try {
            requestPermissions(
                    new String[]{android.Manifest.permission.READ_EXTERNAL_STORAGE}, REQ_STORAGE);
        } catch (Exception e) {
            return true;
        }
        return false;
    }

    @Override
    public void onRequestPermissionsResult(int code, String[] perms, int[] results) {
        super.onRequestPermissionsResult(code, perms, results);
        // 不管给不给都继续发：给了能读 MediaStore；不给的话，系统分享自带的
        // 临时权限通常也够用，真读不到会在 Transfer 里报明确的错误。
        startSend();
    }

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        collect(getIntent());

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        int pad = (int) (20 * getResources().getDisplayMetrics().density);
        root.setPadding(pad, pad, pad, pad);

        TextView title = new TextView(this);
        title.setText("发送到电脑");
        title.setTextSize(20);
        root.addView(title);

        hint = new TextView(this);
        hint.setText(uris.isEmpty()
                ? "没有收到文件"
                : "共 " + uris.size() + " 个文件，正在查找设备…");
        hint.setTextSize(14);
        int mt = (int) (8 * getResources().getDisplayMetrics().density);
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        lp.topMargin = mt;
        root.addView(hint, lp);

        Button close = new Button(this);
        close.setText("取消");
        close.setOnClickListener(v -> finish());
        root.addView(close);

        setContentView(root);

        if (uris.isEmpty()) {
            return;
        }
        // 有权限就直接发；没有则先弹权限框，结果回调里再 startSend()。
        if (ensureReadPermission()) {
            startSend();
        }
    }

    /** 找设备并发送。可能被 onCreate 直接调用，也可能等权限回调。 */
    private void startSend() {
        if (uris.isEmpty() || sendStarted) {
            return;
        }
        sendStarted = true;
        ShareCore.bootstrap(this);
        // 允许显式指定目标（调试/自动化测试用）：--es target_host 192.168.1.20
        final String forcedHost = getIntent().getStringExtra("target_host");
        new Thread(() -> {
            Bridge.Peer target = forcedHost != null && !forcedHost.isEmpty()
                    ? findHost(forcedHost, 8000)
                    : waitForTarget(8000);
            android.util.Log.i("SendActivity", "forced=" + forcedHost + " target="
                    + (target == null ? "null" : target.name + "@" + target.host + ":" + target.port)
                    + " peers=" + Bridge.peers().size());
            runOnUiThread(() -> {
                if (target == null) {
                    hint.setText("没找到可用设备，请确认电脑端「华为分享」已打开");
                    return;
                }
                hint.setText("正在发送到 " + target.name + "…");
                Transfer.sendFiles(this, target, uris, new Transfer.Callback() {
                    @Override
                    public void onDone(boolean ok, String message) {
                        runOnUiThread(() -> {
                            Toast.makeText(SendActivity.this, message, Toast.LENGTH_LONG).show();
                            finish();
                        });
                    }
                });
            });
        }, "hishare-sendpicker").start();
    }

    private void collect(Intent intent) {
        if (intent == null) {
            return;
        }
        // 调试/自动化入口：--es target_paths "/a.txt,/b.txt"。
        // adb 的 am start 没法塞 Parcelable 数组，多文件只能这么测。
        String extras = intent.getStringExtra("target_paths");
        if (extras != null && !extras.isEmpty()) {
            for (String p : extras.split(",")) {
                String t = p.trim();
                if (!t.isEmpty()) {
                    uris.add(Uri.fromFile(new java.io.File(t)));
                }
            }
            return;
        }
        String action = intent.getAction();
        if (Intent.ACTION_SEND.equals(action)) {
            Uri one = intent.getParcelableExtra(Intent.EXTRA_STREAM);
            if (one != null) {
                uris.add(one);
            }
        } else if (Intent.ACTION_SEND_MULTIPLE.equals(action)) {
            ArrayList<Uri> many = intent.getParcelableArrayListExtra(Intent.EXTRA_STREAM);
            if (many != null) {
                uris.addAll(many);
            }
        }
    }

    /** 轮询 8 秒找一台在线且能接收的设备。 */
    private Bridge.Peer waitForTarget(long millis) {
        long start = System.currentTimeMillis();
        long deadline = start + millis;
        String preferredHost = Prefs.defaultSendHost(this);
        long preferredDeadline = start + Math.min(millis, 2500);
        Bridge.Peer fallback = null;
        while (System.currentTimeMillis() < deadline) {
            for (Bridge.Peer p : Bridge.peers()) {
                if (p.online && p.accepts && p.port > 0) {
                    if (preferredHost != null && !preferredHost.isEmpty()
                            && preferredHost.equals(p.host)) {
                        return p;
                    }
                    if (fallback == null) {
                        fallback = p;
                    }
                }
            }
            if (fallback != null && System.currentTimeMillis() >= preferredDeadline) {
                return fallback;
            }
            try {
                Thread.sleep(400);
            } catch (InterruptedException e) {
                return fallback;
            }
        }
        return fallback;
    }

    /** 等指定 IP 出现（不要求 accepts，方便测非华为端）。 */
    private Bridge.Peer findHost(String host, long millis) {
        long deadline = System.currentTimeMillis() + millis;
        while (System.currentTimeMillis() < deadline) {
            for (Bridge.Peer p : Bridge.peers()) {
                if (host.equals(p.host) && p.online && p.port > 0) {
                    return p;
                }
            }
            try {
                Thread.sleep(300);
            } catch (InterruptedException e) {
                return null;
            }
        }
        return null;
    }
}
