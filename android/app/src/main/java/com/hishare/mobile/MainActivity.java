package com.hishare.mobile;

import android.app.Activity;
import android.content.ClipData;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.HorizontalScrollView;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import java.util.ArrayList;
import java.util.List;

/**
 * 主界面。刻意不用 AppCompat / RecyclerView / Compose：
 * 只用平台控件，APK 才能压到几百 KB。
 *
 * <p>三段式：顶部状态 + 设备列表（点设备发送）+ 传输记录。
 * 事件处理在 {@link BridgePump} 里，界面只负责显示。
 */
public class MainActivity extends Activity implements BridgePump.Listener {
    private final List<Bridge.Peer> peers = new ArrayList<>();

    /** 离线设备在列表里最多再留这么久，之后就让位——列表不是历史记录。 */
    private static final long STALE_HIDE_MS = 5 * 60 * 1000L;

    private TextView statusView;
    private TextView hintView;
    private TextView nameView;
    private LinearLayout peerList;
    private TextView historyView;
    /** 传输记录的纵向滚动容器（外层还有一个横向的，管长行）。 */
    private ScrollView historyScroll;

    private String lastPeerSig = "";
    private String lastHistorySig = "";

    private Bridge.Peer pendingTarget;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        buildUi();
        ShareCore.bootstrap(this);
        startKeepAliveService(new Intent(this, ShareService.class));
        BridgePump.start(this);
    }

    private void startKeepAliveService(Intent intent) {
        try {
            if (android.os.Build.VERSION.SDK_INT >= 26) {
                startForegroundService(intent);
            } else {
                startService(intent);
            }
        } catch (Exception e) {
            // 前台服务起不来只影响后台保活，不该让界面崩。
            android.util.Log.w("MainActivity", "前台服务启动失败", e);
        }
    }

    @Override
    protected void onResume() {
        super.onResume();
        BridgePump.setListener(this);
        ShareCore.refreshNics(this);
        renderHistory();
        // 注意：这里绝不能自己调 Bridge.poll()——事件队列是单消费者，
        // 界面把事件取走就轮不到 BridgePump 去发布文件了。
        // 泵每 500ms 推一次快照，够快了。
    }

    @Override
    protected void onPause() {
        super.onPause();
        BridgePump.setListener(null);
    }

    private void buildUi() {
        float d = getResources().getDisplayMetrics().density;
        int pad = (int) (16 * d);

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(0xFFF5F6F8);

        LinearLayout header = new LinearLayout(this);
        header.setOrientation(LinearLayout.VERTICAL);
        header.setBackgroundColor(0xFF1F6FEB);
        header.setPadding(pad, pad, pad, pad);

        TextView title = new TextView(this);
        title.setText("华为分享");
        title.setTextColor(0xFFFFFFFF);
        title.setTextSize(22);
        header.addView(title);

        statusView = new TextView(this);
        statusView.setTextColor(0xFFD7E6FF);
        statusView.setTextSize(13);
        statusView.setText("正在启动…");
        LinearLayout.LayoutParams slp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        slp.topMargin = (int) (4 * d);
        header.addView(statusView, slp);
        root.addView(header);

        TextView listTitle = new TextView(this);
        listTitle.setText("附近的设备");
        listTitle.setTextSize(14);
        listTitle.setPadding(pad, pad, pad, (int) (4 * d));
        root.addView(listTitle);

        // 设置行：改本机名字（对端看到的名字）+ 手动扫描。
        LinearLayout tools = new LinearLayout(this);
        tools.setOrientation(LinearLayout.HORIZONTAL);
        tools.setPadding(pad, 0, (int) (10 * d), (int) (6 * d));

        Button rename = new Button(this);
        rename.setText("本机名字");
        rename.setAllCaps(false);
        rename.setTextSize(13);
        rename.setOnClickListener(v -> showRenameDialog());
        tools.addView(rename);

        Button scan = new Button(this);
        scan.setText("扫描设备");
        scan.setAllCaps(false);
        scan.setTextSize(13);
        scan.setOnClickListener(v -> doScan());
        tools.addView(scan);

        Button settings = new Button(this);
        settings.setText("设置");
        settings.setAllCaps(false);
        settings.setTextSize(13);
        settings.setOnClickListener(v -> showSettingsDialog());
        tools.addView(settings);

        root.addView(tools);

        TextView deviceNameView = new TextView(this);
        deviceNameView.setTextSize(12);
        deviceNameView.setTextColor(0xFF666666);
        deviceNameView.setPadding(pad, 0, pad, (int) (4 * d));
        deviceNameView.setText("本机名字：" + ShareCore.deviceName());
        root.addView(deviceNameView);
        nameView = deviceNameView;

        ScrollView scroll = new ScrollView(this);
        LinearLayout.LayoutParams scp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, 0, 1f);
        root.addView(scroll, scp);

        LinearLayout body = new LinearLayout(this);
        body.setOrientation(LinearLayout.VERTICAL);
        scroll.addView(body, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        peerList = new LinearLayout(this);
        peerList.setOrientation(LinearLayout.VERTICAL);
        body.addView(peerList);

        hintView = new TextView(this);
        hintView.setText("正在搜索同局域网设备…\n确保电脑端「华为分享」已打开，并连同一个 WiFi");
        hintView.setTextSize(13);
        hintView.setGravity(Gravity.CENTER);
        hintView.setPadding(pad, (int) (32 * d), pad, pad);
        body.addView(hintView);

        TextView histTitle = new TextView(this);
        histTitle.setText("传输记录");
        histTitle.setTextSize(14);
        histTitle.setPadding(pad, pad, pad, (int) (4 * d));
        root.addView(histTitle);

        // 传输记录一条一行，行数一多必须能纵向滚。之前只有一层 HorizontalScrollView，
        // 纵向根本没有滚动容器，超出的记录就永远看不到（只剩横向能拖）。
        //
        // 现在是「横向外层 + 纵向内层」：内层 ScrollView 吃纵向手势，横向的漏给
        // 外层 HorizontalScrollView，长行（文件名很长时）仍然能左右看全。
        // 两层各管一个轴，不会互相抢；也不要反过来套（ScrollView 里放
        // HorizontalScrollView），那样横滑很容易被外层竖滚抢走。
        // 110dp 刚好四五条的高度，也是这块钱的「下限」：高度是写死的固定值，
        // 分屏/小屏最多把上面的列表挤小，不会把这块钱压没。
        final int histH = (int) (110 * d);
        HorizontalScrollView hscroll = new HorizontalScrollView(this);
        hscroll.setBackgroundColor(0xFF101418);
        LinearLayout.LayoutParams hlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, histH);
        root.addView(hscroll, hlp);

        historyScroll = new ScrollView(this);
        historyScroll.setVerticalScrollBarEnabled(true);
        historyScroll.setFillViewport(true);
        hscroll.addView(historyScroll, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.MATCH_PARENT));

        historyView = new TextView(this);
        historyView.setTextColor(0xFFB8E0B8);
        historyView.setTextSize(11);
        historyView.setPadding((int) (10 * d), (int) (8 * d), (int) (10 * d), (int) (8 * d));
        // 一行一条不折行：折行会把「时间 方向 文件名」三列挤得对不齐，
        // 长行交给外层横向滚动去看。
        historyView.setHorizontallyScrolling(true);
        historyView.setText("");
        historyScroll.addView(historyView, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        LinearLayout footer = new LinearLayout(this);
        footer.setOrientation(LinearLayout.HORIZONTAL);
        footer.setPadding((int) (12 * d), (int) (8 * d), (int) (12 * d), (int) (8 * d));

        Button pick = new Button(this);
        pick.setText("选择文件发送");
        pick.setOnClickListener(v -> openPickerFor(null));
        LinearLayout.LayoutParams plp = new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        footer.addView(pick, plp);

        Button open = new Button(this);
        open.setText("打开目录");
        open.setOnClickListener(v -> openDownloadFolder());
        footer.addView(open);
        root.addView(footer);

        setContentView(root);
    }

    /** 改本机在局域网里显示的名字。 */
    private void showRenameDialog() {
        final android.widget.EditText input = new android.widget.EditText(this);
        input.setText(ShareCore.deviceName());
        input.setSelectAllOnFocus(true);
        input.setSingleLine(true);
        float d = getResources().getDisplayMetrics().density;
        int pad = (int) (20 * d);

        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(pad, (int) (8 * d), pad, 0);

        TextView tip = new TextView(this);
        tip.setText("这个名字会显示在电脑和其他手机的设备列表里。");
        tip.setTextSize(12);
        tip.setTextColor(0xFF666666);
        box.addView(tip);
        box.addView(input);

        new android.app.AlertDialog.Builder(this)
                .setTitle("本机名字")
                .setView(box)
                .setPositiveButton("保存", (dialog, which) -> applyRename(input.getText().toString()))
                .setNeutralButton("恢复默认", (dialog, which) ->
                        applyRename(DeviceName.defaultName(this)))
                .setNegativeButton("取消", null)
                .show();
    }

    private void applyRename(String raw) {
        String applied = ShareCore.rename(this, raw);
        if (applied == null) {
            android.widget.Toast.makeText(this, "改名失败，请重试",
                    android.widget.Toast.LENGTH_LONG).show();
            return;
        }
        if (nameView != null) {
            nameView.setText("本机名字：" + applied);
        }
        lastPeerSig = "";
        android.widget.Toast.makeText(this,
                "已改名为「" + applied + "」，对方设备列表里最多一秒就会更新",
                android.widget.Toast.LENGTH_LONG).show();
        updateStatus();
    }

    /** 收包相关开关。 */
    private void showSettingsDialog() {
        float d = getResources().getDisplayMetrics().density;
        int pad = (int) (20 * d);

        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(pad, (int) (8 * d), pad, 0);

        android.widget.CheckBox apk = new android.widget.CheckBox(this);
        apk.setText("收到安装包（.apk）后自动打开安装界面");
        apk.setTextSize(14);
        apk.setChecked(Prefs.apkAutoInstall(this));
        box.addView(apk);

        TextView apkTip = new TextView(this);
        apkTip.setText("会先校验安装包完整性；系统不允许普通应用静默安装，所以仍需你点一下「安装」。");
        apkTip.setTextSize(12);
        apkTip.setTextColor(0xFF666666);
        box.addView(apkTip);

        android.widget.CheckBox clip = new android.widget.CheckBox(this);
        clip.setText("收到的文字同时存一份 .txt 到「下载/Huawei Share」");
        clip.setTextSize(14);
        clip.setChecked(Prefs.clipboardToFile(this));
        LinearLayout.LayoutParams clp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        clp.topMargin = (int) (16 * d);
        box.addView(clip, clp);

        TextView clipTip = new TextView(this);
        clipTip.setText("文字照旧也会进剪贴板；关掉就只在剪贴板里。");
        clipTip.setTextSize(12);
        clipTip.setTextColor(0xFF666666);
        box.addView(clipTip);

        android.widget.CheckBox confirm = new android.widget.CheckBox(this);
        confirm.setText("别人发文件过来时，先问我一句再收");
        confirm.setTextSize(14);
        confirm.setChecked(Prefs.confirmReceive(this));
        LinearLayout.LayoutParams cfp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        cfp.topMargin = (int) (16 * d);
        box.addView(confirm, cfp);

        TextView confirmTip = new TextView(this);
        confirmTip.setText("会弹一个系统样式的窗口，写明对方是谁、几个文件、多大，"
                + "可以点「接收」或「拒绝」。关掉就回到谁连上就直接收。");
        confirmTip.setTextSize(12);
        confirmTip.setTextColor(0xFF666666);
        box.addView(confirmTip);

        new android.app.AlertDialog.Builder(this)
                .setTitle("设置")
                .setView(box)
                .setPositiveButton("保存", (dialog, which) -> {
                    Prefs.setApkAutoInstall(this, apk.isChecked());
                    Prefs.setClipboardToFile(this, clip.isChecked());
                    Prefs.setConfirmReceive(this, confirm.isChecked());
                    android.widget.Toast.makeText(this, "设置已保存",
                            android.widget.Toast.LENGTH_SHORT).show();
                })
                .setNegativeButton("取消", null)
                .show();
    }

    /** 「扫描」按钮：让对方立刻重新广播，我们这边也会立刻广播一次。 */
    private void doScan() {
        ShareCore.requestScan();
        lastPeerSig = "";
        android.widget.Toast.makeText(this, "正在扫描…", android.widget.Toast.LENGTH_SHORT).show();
    }

    private void updateStatus() {
        int usable = 0;
        for (Bridge.Peer p : peers) {
            if (p.online && p.accepts) {
                usable++;
            }
        }
        String status = usable > 0
                ? "在线设备 " + usable + " 台 · " + ShareCore.deviceName() + " · 正在等待接收"
                : ShareCore.deviceName() + " · 正在搜索…";
        if (!status.equals(statusView.getText().toString())) {
            statusView.setText(status);
        }
    }

    /** 跳到公共「下载/Huawei Share」，让用户马上看到刚收的文件。 */
    private void openDownloadFolder() {
        try {
            Intent i = new Intent(Intent.ACTION_VIEW);
            i.setType("resource/folder");
            i.setData(Uri.parse("content://com.android.externalstorage.documents/document/"
                    + "primary%3ADownload%2FHuawei%20Share"));
            startActivity(i);
        } catch (Exception e) {
            // 有些 ROM 没有支持该 MIME 的文件管理器，退回系统文件选择器。
            try {
                startActivity(new Intent(android.app.DownloadManager.ACTION_VIEW_DOWNLOADS));
            } catch (Exception ignored) {
                android.widget.Toast.makeText(this,
                        "文件在「下载/Huawei Share」", android.widget.Toast.LENGTH_LONG).show();
            }
        }
    }

    private void openPickerFor(Bridge.Peer target) {
        pendingTarget = target;
        Intent intent = new Intent(Intent.ACTION_GET_CONTENT);
        intent.setType("*/*");
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.putExtra(Intent.EXTRA_ALLOW_MULTIPLE, true);
        try {
            startActivityForResult(
                    Intent.createChooser(intent, "选择要发送的文件"), 1001);
        } catch (Exception e) {
            android.widget.Toast.makeText(this, "打不开文件选择器：" + e,
                    android.widget.Toast.LENGTH_LONG).show();
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        if (requestCode != 1001 || resultCode != RESULT_OK || data == null) {
            return;
        }
        List<Uri> uris = new ArrayList<>();
        ClipData clip = data.getClipData();
        if (clip != null) {
            for (int i = 0; i < clip.getItemCount(); i++) {
                uris.add(clip.getItemAt(i).getUri());
            }
        } else if (data.getData() != null) {
            uris.add(data.getData());
        }
        if (uris.isEmpty()) {
            return;
        }
        Bridge.Peer target = pendingTarget != null ? pendingTarget : firstTarget();
        pendingTarget = null;
        if (target == null) {
            android.widget.Toast.makeText(this, "没有可用设备，先让电脑端打开华为分享",
                    android.widget.Toast.LENGTH_LONG).show();
            return;
        }
        final Bridge.Peer chosen = target;
        Transfer.sendFiles(this, chosen, uris, (ok, message) -> runOnUiThread(() -> {
            android.widget.Toast.makeText(this, message,
                    android.widget.Toast.LENGTH_LONG).show();
            History.add(this, "发", message);
            renderHistory();
        }));
    }

    private Bridge.Peer firstTarget() {
        for (Bridge.Peer p : peers) {
            if (p.online && p.accepts && p.port > 0) {
                return p;
            }
        }
        return null;
    }

    @Override
    public void onSnapshot(Bridge.Snapshot snap) {
        peers.clear();
        peers.addAll(snap.peers);
        renderPeers();
        renderHistory();
        updateStatus();
    }

    /**
     * 只在设备列表真的变了才重建视图。
     *
     * <p>泵每 500ms 推一次快照，如果每次都 removeAllViews + addView，
     * 界面会一直在布局，既费电又会让 uiautomator 拿不到 idle 状态。
     */
    private void renderPeers() {
        // 离线的设备留着让用户知道它存在，但挂了太久（默认 5 分钟）就该让位了，
        // 否则关掉电脑一整天，列表里还挂着一条永远不会回的记录。
        List<Bridge.Peer> shown = new ArrayList<>();
        for (Bridge.Peer p : peers) {
            if (!p.online && p.idleMs > STALE_HIDE_MS) {
                continue;
            }
            shown.add(p);
        }
        StringBuilder sig = new StringBuilder();
        for (Bridge.Peer p : shown) {
            sig.append(p.host).append('|').append(p.name).append('|')
                    .append(p.online).append('|').append(p.accepts).append(';');
        }
        String key = sig.toString();
        if (key.equals(lastPeerSig)) {
            return;
        }
        lastPeerSig = key;

        peerList.removeAllViews();
        if (shown.isEmpty()) {
            hintView.setVisibility(View.VISIBLE);
            return;
        }
        hintView.setVisibility(View.GONE);
        float d = getResources().getDisplayMetrics().density;
        int pad = (int) (14 * d);

        for (Bridge.Peer p : shown) {
            LinearLayout card = new LinearLayout(this);
            card.setOrientation(LinearLayout.HORIZONTAL);
            card.setBackgroundColor(0xFFFFFFFF);
            card.setPadding(pad, pad, pad, pad);
            card.setGravity(Gravity.CENTER_VERTICAL);
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
            int m = (int) (10 * d);
            lp.setMargins(m, (int) (4 * d), m, (int) (4 * d));
            card.setLayoutParams(lp);

            ImageView icon = new ImageView(this);
            icon.setImageResource(p.iconRes());
            LinearLayout.LayoutParams ilp = new LinearLayout.LayoutParams(
                    (int) (34 * d), (int) (34 * d));
            ilp.rightMargin = (int) (12 * d);
            card.addView(icon, ilp);

            LinearLayout texts = new LinearLayout(this);
            texts.setOrientation(LinearLayout.VERTICAL);

            TextView name = new TextView(this);
            name.setText(p.name);
            name.setTextSize(16);
            name.setTextColor(p.online ? 0xFF101418 : 0xFF888888);
            texts.addView(name);

            TextView sub = new TextView(this);
            sub.setText(p.subtitle());
            sub.setTextSize(12);
            sub.setTextColor(p.online && p.accepts ? 0xFF666666 : 0xFF999999);
            texts.addView(sub);

            if (p.canSend()) {
                TextView action = new TextView(this);
                action.setText("点这里发送文件 →");
                action.setTextSize(12);
                action.setTextColor(0xFF1F6FEB);
                action.setPadding(0, (int) (6 * d), 0, 0);
                texts.addView(action);
            }

            card.addView(texts, new LinearLayout.LayoutParams(0,
                    ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

            if (p.canSend()) {
                card.setOnClickListener(v -> openPickerFor(p));
                card.setAlpha(1f);
            } else {
                // 离线/没开分享的卡片留在列表里（用户知道这台设备存在），
                // 但点不动、整体压暗，免得点半天没反应。
                card.setAlpha(0.55f);
                card.setBackgroundColor(0xFFF2F3F5);
            }

            peerList.addView(card);
        }
    }

    private void renderHistory() {
        List<History.Item> items = History.recent(this, 20);
        StringBuilder sb = new StringBuilder();
        if (items.isEmpty()) {
            sb.append("（还没有记录）");
        } else {
            // History 里新记录插在 0 号位（最新在前），这里倒着拼，
            // 让屏幕上「最下面一行＝最新一条」——这样滚到底就等于看最新进度，
            // 和终端日志的手感一致。
            for (int i = items.size() - 1; i >= 0; i--) {
                History.Item it = items.get(i);
                sb.append(it.time).append("  ").append(it.dir).append("  ")
                        .append(it.text).append('\n');
            }
        }
        String text = sb.toString();
        if (!text.equals(lastHistorySig)) {
            lastHistorySig = text;
            historyView.setText(text);
            // 等这一帧布局完成（text 变了，TextView 高度要重新量）再滚，
            // 立刻滚会按旧高度算，停在中间。
            historyView.post(() -> {
                if (historyScroll != null) {
                    historyScroll.fullScroll(View.FOCUS_DOWN);
                }
            });
        }
    }
}

