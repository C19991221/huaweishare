package com.hishare.mobile;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.ClipData;
import android.content.Intent;
import android.graphics.Typeface;
import android.net.Uri;
import android.os.Bundle;
import android.provider.Settings;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.CheckBox;
import android.widget.FrameLayout;
import android.widget.HorizontalScrollView;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

import java.util.ArrayList;
import java.util.List;

/**
 * 主界面。刻意不用 AppCompat / RecyclerView / Compose：
 * 只用平台控件，APK 才能压到几百 KB。
 *
 * <p>顶部渐变状态区 + 功能卡（后台常驻 / 悬浮窗 / Root）+ 设备列表 + 传输记录。
 * 事件处理在 {@link BridgePump} 里，界面只负责显示。
 */
public class MainActivity extends Activity implements BridgePump.Listener {
    private final List<Bridge.Peer> peers = new ArrayList<>();

    /** 离线设备在列表里最多再留这么久，之后就让位——列表不是历史记录。 */
    private static final long STALE_HIDE_MS = 5 * 60 * 1000L;

    private TextView statusView;
    private TextView hintView;
    private TextView nameView;
    private TextView keepAliveChip;
    private TextView overlayChip;
    private TextView rootChip;
    private TextView versionPill;
    private LinearLayout peerList;
    private TextView historyView;
    /** 传输记录的纵向滚动容器（外层还有一个横向的，管长行）。 */
    private ScrollView historyScroll;

    private String lastPeerSig = "";
    private String lastHistorySig = "";

    private Bridge.Peer pendingTarget;
    private float density;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        density = getResources().getDisplayMetrics().density;
        buildUi();
        ShareCore.bootstrap(this);
        if (Prefs.keepAlive(this)) {
            startKeepAliveService();
        }
        BridgePump.start(this);
        // 启动时探测一次 root（首次会弹 Magisk / KernelSU 授权框，之后系统记住）。
        RootUtil.requestAsync(this, granted -> refreshPermissionChips());
        // 启动后静默查一次更新，有新版本用全局悬浮窗提示（无权限走通知）。
        UpdateChecker.checkAsync(this, false, (r, manual) -> {
            UpdateChecker.promptIfNeeded(this, r, manual);
        });
    }

    private void startKeepAliveService() {
        try {
            Intent intent = new Intent(this, ShareService.class);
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

    private void stopKeepAliveService() {
        try {
            stopService(new Intent(this, ShareService.class));
        } catch (Exception ignored) {
        }
    }

    @Override
    protected void onResume() {
        super.onResume();
        BridgePump.setListener(this);
        ShareCore.refreshNics(this);
        renderHistory();
        refreshPermissionChips();
        updateStatus();
        // 注意：这里绝不能自己调 Bridge.poll()——事件队列是单消费者，
        // 界面把事件取走就轮不到 BridgePump 去发布文件了。
        // 泵每 500ms 推一次快照，够快了。
    }

    @Override
    protected void onPause() {
        super.onPause();
        BridgePump.setListener(null);
    }

    private int dp(float v) {
        return (int) (v * density + 0.5f);
    }

    private TextView chip(String text, int bgRes, int textColor, int textSize) {
        TextView tv = new TextView(this);
        tv.setText(text);
        tv.setTextSize(textSize);
        tv.setTextColor(textColor);
        tv.setGravity(Gravity.CENTER);
        tv.setBackgroundResource(bgRes);
        tv.setPadding(dp(12), dp(7), dp(12), dp(7));
        return tv;
    }

    private void buildUi() {
        int pad = dp(16);

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(0xFFF3F5F9);

        // ---------- 顶部渐变区 ----------
        LinearLayout header = new LinearLayout(this);
        header.setOrientation(LinearLayout.VERTICAL);
        header.setBackgroundResource(R.drawable.bg_header);
        header.setPadding(pad, dp(20), pad, dp(24));

        LinearLayout titleRow = new LinearLayout(this);
        titleRow.setOrientation(LinearLayout.HORIZONTAL);
        titleRow.setGravity(Gravity.CENTER_VERTICAL);

        TextView title = new TextView(this);
        title.setText("华为分享");
        title.setTextColor(0xFFFFFFFF);
        title.setTextSize(22);
        title.setTypeface(null, Typeface.BOLD);
        titleRow.addView(title, new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        versionPill = chip("v" + UpdateChecker.currentVersion(this),
                R.drawable.bg_header_pill, 0xFFEAF2FF, 11);
        titleRow.addView(versionPill);

        header.addView(titleRow);

        statusView = new TextView(this);
        statusView.setTextColor(0xFFDCE9FF);
        statusView.setTextSize(13);
        statusView.setText("正在启动…");
        LinearLayout.LayoutParams slp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        slp.topMargin = dp(6);
        header.addView(statusView, slp);
        root.addView(header);

        // ---------- 中部滚动内容 ----------
        ScrollView scroll = new ScrollView(this);
        LinearLayout.LayoutParams scp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, 0, 1f);
        root.addView(scroll, scp);

        LinearLayout body = new LinearLayout(this);
        body.setOrientation(LinearLayout.VERTICAL);
        body.setPadding(dp(14), 0, dp(14), dp(10));
        scroll.addView(body, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        // 功能状态卡片：点一下进入「权限与更新」
        LinearLayout card = new LinearLayout(this);
        card.setOrientation(LinearLayout.VERTICAL);
        card.setBackgroundResource(R.drawable.bg_status_card);
        card.setPadding(pad, dp(14), pad, dp(14));
        LinearLayout.LayoutParams cardLp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        cardLp.topMargin = -(dp(14));
        body.addView(card, cardLp);

        LinearLayout chipRow = new LinearLayout(this);
        chipRow.setOrientation(LinearLayout.HORIZONTAL);
        chipRow.setGravity(Gravity.CENTER_VERTICAL);

        keepAliveChip = chip("常驻：…", R.drawable.bg_pill, 0xFF0B4FBF, 11);
        chipRow.addView(keepAliveChip, new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        overlayChip = chip("悬浮窗：…", R.drawable.bg_pill, 0xFF0B4FBF, 11);
        LinearLayout.LayoutParams clp = new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        clp.setMarginStart(dp(6));
        chipRow.addView(overlayChip, clp);

        rootChip = chip("Root：…", R.drawable.bg_pill, 0xFF0B4FBF, 11);
        LinearLayout.LayoutParams rlp = new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        rlp.setMarginStart(dp(6));
        chipRow.addView(rootChip, rlp);

        card.addView(chipRow);

        TextView manage = new TextView(this);
        manage.setText("权限管理 · 悬浮窗 / Root / 检查更新  ›");
        manage.setTextSize(12);
        manage.setTextColor(0xFF5B6B82);
        manage.setPadding(0, dp(10), 0, 0);
        card.addView(manage);

        card.setOnClickListener(v -> showPermissionsDialog());


        // 工具行：改名 / 扫描 / 设置
        LinearLayout tools = new LinearLayout(this);
        tools.setOrientation(LinearLayout.HORIZONTAL);
        LinearLayout.LayoutParams tlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        tlp.topMargin = dp(12);
        body.addView(tools, tlp);

        TextView rename = chip("本机名字", R.drawable.bg_button_secondary, 0xFF0B4FBF, 13);
        rename.setOnClickListener(v -> showRenameDialog());
        tools.addView(rename, new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        TextView scan = chip("扫描设备", R.drawable.bg_button_secondary, 0xFF0B4FBF, 13);
        LinearLayout.LayoutParams slp2 = new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        slp2.setMarginStart(dp(8));
        scan.setOnClickListener(v -> doScan());
        tools.addView(scan, slp2);

        TextView settings = chip("设置", R.drawable.bg_button_secondary, 0xFF0B4FBF, 13);
        LinearLayout.LayoutParams stp = new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        stp.setMarginStart(dp(8));
        settings.setOnClickListener(v -> showSettingsDialog());
        tools.addView(settings, stp);

        nameView = new TextView(this);
        nameView.setTextSize(12);
        nameView.setTextColor(0xFF7A8699);
        LinearLayout.LayoutParams nlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        nlp.topMargin = dp(10);
        nameView.setPadding(dp(4), 0, 0, 0);
        nameView.setText("本机名字：" + ShareCore.deviceName());
        body.addView(nameView, nlp);

        TextView listTitle = new TextView(this);
        listTitle.setText("附近的设备");
        listTitle.setTextSize(14);
        listTitle.setTypeface(null, Typeface.BOLD);
        listTitle.setTextColor(0xFF1B2430);
        LinearLayout.LayoutParams ltlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        ltlp.topMargin = dp(16);
        body.addView(listTitle, ltlp);

        peerList = new LinearLayout(this);
        peerList.setOrientation(LinearLayout.VERTICAL);
        body.addView(peerList);

        hintView = new TextView(this);
        hintView.setText("正在搜索同局域网设备…\n确保电脑端「华为分享」已打开，并连同一个 WiFi");
        hintView.setTextSize(13);
        hintView.setTextColor(0xFF8A93A0);
        hintView.setGravity(Gravity.CENTER);
        hintView.setPadding(pad, dp(30), pad, pad);
        body.addView(hintView);

        TextView histTitle = new TextView(this);
        histTitle.setText("传输记录");
        histTitle.setTextSize(14);
        histTitle.setTypeface(null, Typeface.BOLD);
        histTitle.setTextColor(0xFF1B2430);
        LinearLayout.LayoutParams htlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        htlp.topMargin = dp(10);
        body.addView(histTitle, htlp);

        // 传输记录一条一行，行数一多必须能纵向滚。之前只有一层 HorizontalScrollView，
        // 纵向根本没有滚动容器，超出的记录就永远看不到（只剩横向能拖）。
        //
        // 现在是「横向外层 + 纵向内层」：内层 ScrollView 吃纵向手势，横向的漏给
        // 外层 HorizontalScrollView，长行（文件名很长时）仍然能左右看全。
        // 两层各管一个轴，不会互相抢；也不要反过来套（ScrollView 里放
        // HorizontalScrollView），那样横滑很容易被外层竖滚抢走。
        final int histH = dp(120);
        HorizontalScrollView hscroll = new HorizontalScrollView(this);
        hscroll.setBackgroundResource(R.drawable.bg_console);
        LinearLayout.LayoutParams hlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, histH);
        hlp.topMargin = dp(8);
        body.addView(hscroll, hlp);

        historyScroll = new ScrollView(this);
        historyScroll.setVerticalScrollBarEnabled(true);
        historyScroll.setFillViewport(true);
        hscroll.addView(historyScroll, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.MATCH_PARENT));

        historyView = new TextView(this);
        historyView.setTextColor(0xFF9FE3B4);
        historyView.setTextSize(11);
        historyView.setPadding(dp(12), dp(9), dp(12), dp(9));
        // 一行一条不折行：折行会把「时间 方向 文件名」三列挤得对不齐，
        // 长行交给外层横向滚动去看。
        historyView.setHorizontallyScrolling(true);
        historyView.setText("");
        historyScroll.addView(historyView, new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        // ---------- 底部操作区 ----------
        LinearLayout footer = new LinearLayout(this);
        footer.setOrientation(LinearLayout.HORIZONTAL);
        footer.setBackgroundColor(0xFFFFFFFF);
        footer.setPadding(dp(14), dp(10), dp(14), dp(10));

        TextView pick = chip("选择文件发送", R.drawable.bg_button_primary, 0xFFFFFFFF, 15);
        pick.setOnClickListener(v -> openPickerFor(null));
        footer.addView(pick, new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        TextView open = chip("打开目录", R.drawable.bg_button_secondary, 0xFF0B4FBF, 14);
        LinearLayout.LayoutParams olp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        olp.setMarginStart(dp(10));
        open.setOnClickListener(v -> openDownloadFolder());
        footer.addView(open, olp);

        root.addView(footer);

        setContentView(root);
    }

    private void refreshPermissionChips() {
        keepAliveChip.setText("常驻：" + (Prefs.keepAlive(this) ? "开" : "关"));
        overlayChip.setText("悬浮窗：" + (OverlayPrompt.canDraw(this) ? "已授" : "未授"));
        Boolean r = RootUtil.cached();
        rootChip.setText("Root：" + (r == null ? "检测中" : (r ? "已授权" : "未授权")));
        if (versionPill != null) {
            versionPill.setText("v" + UpdateChecker.currentVersion(this));
        }
    }

    /** 权限与更新：悬浮窗、Root、检查更新。 */
    private void showPermissionsDialog() {
        int pad = dp(20);
        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(pad, dp(8), pad, 0);

        TextView overlayTip = new TextView(this);
        overlayTip.setText("悬浮窗权限：有了它，接收确认和版本提示会显示在所有界面之上"
                + "（当前：" + (OverlayPrompt.canDraw(this) ? "已授权" : "未授权") + "）");
        overlayTip.setTextSize(13);
        overlayTip.setTextColor(0xFF333B48);
        box.addView(overlayTip, new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT));

        TextView overlayBtn = chip("打开悬浮窗权限设置 →", R.drawable.bg_button_secondary,
                0xFF0B4FBF, 14);
        LinearLayout.LayoutParams oblp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        oblp.topMargin = dp(8);
        overlayBtn.setOnClickListener(v -> {
            try {
                Intent i = new Intent(Settings.ACTION_MANAGE_OVERLAY_PERMISSION,
                        Uri.parse("package:" + getPackageName()));
                startActivity(i);
            } catch (Exception e) {
                try {
                    startActivity(new Intent(Settings.ACTION_MANAGE_OVERLAY_PERMISSION));
                } catch (Exception e2) {
                    toast("无法打开悬浮窗设置：" + e2.getMessage());
                }
            }
        });
        box.addView(overlayBtn, oblp);

        Boolean r = RootUtil.cached();
        TextView rootTip = new TextView(this);
        rootTip.setText("Root 权限：用于高级操作（静默安装等）。没有 root 或拒绝授权不影响普通使用。"
                + "（当前：" + (r == null ? "未检测" : (r ? "已授权" : "未授权")) + "）");
        rootTip.setTextSize(13);
        rootTip.setTextColor(0xFF333B48);
        LinearLayout.LayoutParams rtlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        rtlp.topMargin = dp(16);
        box.addView(rootTip, rtlp);

        TextView rootBtn = chip("申请 Root 权限", R.drawable.bg_button_secondary, 0xFF0B4FBF, 14);
        LinearLayout.LayoutParams rblp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        rblp.topMargin = dp(8);
        rootBtn.setOnClickListener(v -> {
            toast("正在申请 Root 权限，请在系统或 Magisk 弹窗中允许…");
            RootUtil.requestAsync(this, granted -> {
                refreshPermissionChips();
                toast(granted ? "Root 权限已授予" : "未获得 Root 权限");
            });
        });
        box.addView(rootBtn, rblp);

        TextView verTip = new TextView(this);
        verTip.setText("检查更新：当前版本 " + UpdateChecker.currentVersion(this));
        verTip.setTextSize(13);
        verTip.setTextColor(0xFF333B48);
        LinearLayout.LayoutParams vtlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        vtlp.topMargin = dp(16);
        box.addView(verTip, vtlp);

        TextView verBtn = chip("检查更新", R.drawable.bg_button_secondary, 0xFF0B4FBF, 14);
        LinearLayout.LayoutParams vblp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        vblp.topMargin = dp(8);
        verBtn.setOnClickListener(v -> {
            toast("正在检查更新…");
            UpdateChecker.checkAsync(this, true, (res, manual) -> {
                if (!res.ok) {
                    toast("检查更新失败：" + (res.error == null ? "网络异常" : res.error));
                } else if (res.hasUpdate) {
                    UpdateChecker.promptIfNeeded(this, res, true);
                } else {
                    toast("已是最新版本（" + res.latest + "）");
                }
            });
        });
        box.addView(verBtn, vblp);

        ScrollView sv = new ScrollView(this);
        sv.addView(box);

        new AlertDialog.Builder(this)
                .setTitle("权限与更新")
                .setView(sv)
                .setNegativeButton("关闭", null)
                .show();
    }

    private void toast(String text) {
        Toast.makeText(this, text, Toast.LENGTH_SHORT).show();
    }

    /** 改本机在局域网里显示的名字。 */
    private void showRenameDialog() {
        final android.widget.EditText input = new android.widget.EditText(this);
        input.setText(ShareCore.deviceName());
        input.setSelectAllOnFocus(true);
        input.setSingleLine(true);
        int pad = dp(20);

        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(pad, dp(8), pad, 0);

        TextView tip = new TextView(this);
        tip.setText("这个名字会显示在电脑和其他手机的设备列表里。");
        tip.setTextSize(12);
        tip.setTextColor(0xFF666666);
        box.addView(tip);
        box.addView(input);

        new AlertDialog.Builder(this)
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
            toast("改名失败，请重试");
            return;
        }
        if (nameView != null) {
            nameView.setText("本机名字：" + applied);
        }
        lastPeerSig = "";
        Toast.makeText(this,
                "已改名为「" + applied + "」，对方设备列表里最多一秒就会更新",
                Toast.LENGTH_LONG).show();
        updateStatus();
    }

    /** 收包、后台、悬浮窗相关开关。 */
    private void showSettingsDialog() {
        int pad = dp(20);

        LinearLayout box = new LinearLayout(this);
        box.setOrientation(LinearLayout.VERTICAL);
        box.setPadding(pad, dp(8), pad, 0);

        CheckBox apk = new CheckBox(this);
        apk.setText("收到安装包（.apk）后自动打开安装界面");
        apk.setTextSize(14);
        apk.setChecked(Prefs.apkAutoInstall(this));
        box.addView(apk);

        TextView apkTip = new TextView(this);
        apkTip.setText("会先校验安装包完整性；系统不允许普通应用静默安装，所以仍需你点一下「安装」。");
        apkTip.setTextSize(12);
        apkTip.setTextColor(0xFF666666);
        box.addView(apkTip);

        CheckBox clip = new CheckBox(this);
        clip.setText("收到的文字同时存一份 .txt 到「下载/Huawei Share」");
        clip.setTextSize(14);
        clip.setChecked(Prefs.clipboardToFile(this));
        LinearLayout.LayoutParams clp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        clp.topMargin = dp(12);
        box.addView(clip, clp);

        TextView clipTip = new TextView(this);
        clipTip.setText("文字照旧也会进剪贴板；关掉就只在剪贴板里。");
        clipTip.setTextSize(12);
        clipTip.setTextColor(0xFF666666);
        box.addView(clipTip);

        CheckBox confirm = new CheckBox(this);
        confirm.setText("别人发文件过来时，先问我一句再收");
        confirm.setTextSize(14);
        confirm.setChecked(Prefs.confirmReceive(this));
        LinearLayout.LayoutParams cfp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        cfp.topMargin = dp(12);
        box.addView(confirm, cfp);

        TextView confirmTip = new TextView(this);
        confirmTip.setText("写明对方是谁、几个文件、多大，可以点「接收」或「拒绝」。");
        confirmTip.setTextSize(12);
        confirmTip.setTextColor(0xFF666666);
        box.addView(confirmTip);

        CheckBox keepAlive = new CheckBox(this);
        keepAlive.setText("常驻后台运行（保持接收文件）");
        keepAlive.setTextSize(14);
        keepAlive.setChecked(Prefs.keepAlive(this));
        LinearLayout.LayoutParams kalp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        kalp.topMargin = dp(12);
        box.addView(keepAlive, kalp);

        TextView keepTip = new TextView(this);
        keepTip.setText("开启后由前台服务保活并常驻通知栏；关掉就只在打开 App 时运行。");
        keepTip.setTextSize(12);
        keepTip.setTextColor(0xFF666666);
        box.addView(keepTip);

        CheckBox overlay = new CheckBox(this);
        overlay.setText("用悬浮窗在所有界面提示接收确认");
        overlay.setTextSize(14);
        overlay.setChecked(Prefs.overlayConfirm(this));
        LinearLayout.LayoutParams ovlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        ovlp.topMargin = dp(12);
        box.addView(overlay, ovlp);

        TextView overlayTip = new TextView(this);
        overlayTip.setText("需要悬浮窗权限；没有权限时自动退回普通弹窗 + 通知。");
        overlayTip.setTextSize(12);
        overlayTip.setTextColor(0xFF666666);
        box.addView(overlayTip);

        final String[] chosenHost = {Prefs.defaultSendHost(this)};
        final String[] chosenName = {Prefs.defaultSendName(this)};

        LinearLayout.LayoutParams dslp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        dslp.topMargin = dp(16);

        final TextView defaultSendView = new TextView(this);
        defaultSendView.setTextSize(13);
        defaultSendView.setTextColor(0xFF333B48);
        updateDefaultSendLabel(defaultSendView, chosenHost[0], chosenName[0]);
        box.addView(defaultSendView, dslp);

        TextView defaultSendBtn = chip("选择默认发送设备", R.drawable.bg_button_secondary,
                0xFF0B4FBF, 14);
        LinearLayout.LayoutParams dsblp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        dsblp.topMargin = dp(8);
        defaultSendBtn.setOnClickListener(v -> showDefaultSendPicker(
                defaultSendView, chosenHost, chosenName));
        box.addView(defaultSendBtn, dsblp);

        TextView defaultSendTip = new TextView(this);
        defaultSendTip.setText("手机分享文件时优先发到这台设备；它在离线状态时会自动改用其他在线设备。");
        defaultSendTip.setTextSize(12);
        defaultSendTip.setTextColor(0xFF666666);
        box.addView(defaultSendTip);

        ScrollView sv = new ScrollView(this);
        sv.addView(box);

        new AlertDialog.Builder(this)
                .setTitle("设置")
                .setView(sv)
                .setPositiveButton("保存", (dialog, which) -> {
                    Prefs.setApkAutoInstall(this, apk.isChecked());
                    Prefs.setClipboardToFile(this, clip.isChecked());
                    Prefs.setConfirmReceive(this, confirm.isChecked());
                    boolean wasKeep = Prefs.keepAlive(this);
                    Prefs.setKeepAlive(this, keepAlive.isChecked());
                    Prefs.setOverlayConfirm(this, overlay.isChecked());
                    Prefs.setDefaultSendDevice(this, chosenHost[0], chosenName[0]);
                    if (keepAlive.isChecked() && !wasKeep) {
                        startKeepAliveService();
                    } else if (!keepAlive.isChecked() && wasKeep) {
                        stopKeepAliveService();
                    }
                    refreshPermissionChips();
                    lastPeerSig = "";
                    toast("设置已保存");
                })
                .setNegativeButton("取消", null)
                .show();
    }

    private void updateDefaultSendLabel(TextView view, String host, String name) {
        if (host == null || host.isEmpty()) {
            view.setText("默认发送设备：自动（第一台在线设备）");
        } else {
            String label = name == null || name.isEmpty() ? host : name + "（" + host + "）";
            view.setText("默认发送设备：" + label);
        }
    }

    /** 在已发现的在线设备里指定默认发送目标，或恢复为自动。 */
    private void showDefaultSendPicker(TextView label, String[] chosenHost, String[] chosenName) {
        final List<Bridge.Peer> candidates = new ArrayList<>();
        for (Bridge.Peer p : peers) {
            if (p.online && p.accepts && p.port > 0) {
                candidates.add(p);
            }
        }
        final String[] labels = new String[candidates.size() + 1];
        labels[0] = "自动（第一台在线设备）";
        for (int i = 0; i < candidates.size(); i++) {
            Bridge.Peer p = candidates.get(i);
            String text = p.name;
            if (text == null || text.isEmpty()) {
                text = p.host;
            }
            if (text == null || text.isEmpty()) {
                text = "未命名设备";
            }
            labels[i + 1] = text + "（" + p.host + "）";
        }
        new AlertDialog.Builder(this)
                .setTitle("默认发送设备")
                .setItems(labels, (dialog, which) -> {
                    if (which == 0) {
                        chosenHost[0] = "";
                        chosenName[0] = "";
                    } else {
                        Bridge.Peer p = candidates.get(which - 1);
                        chosenHost[0] = p.host;
                        chosenName[0] = p.name;
                    }
                    updateDefaultSendLabel(label, chosenHost[0], chosenName[0]);
                })
                .setNegativeButton("取消", null)
                .show();
    }

    /** 「扫描」按钮：让对方立刻重新广播，我们这边也会立刻广播一次。 */
    private void doScan() {
        ShareCore.requestScan();
        lastPeerSig = "";
        toast("正在扫描…");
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
        if (nameView != null) {
            String n = "本机名字：" + ShareCore.deviceName();
            if (!n.equals(nameView.getText().toString())) {
                nameView.setText(n);
            }
        }
    }

    /** 跳到公共「下载/Huawei Share」，让用户马上看到刚收的文件。 */
    private void openDownloadFolder() {
        Uri folder = Uri.parse("content://com.android.externalstorage.documents/document/"
                + "primary%3ADownload%2FHuawei%20Share");
        // 目录 URI 的标准 MIME 是 vnd.android.document/directory。以前的 resource/folder
        // 会让某些 ROM 把目录交给短信/云音乐等碰巧声明了该类型的应用；这里优先点名系统文件管理器。
        String[] fileManagers = {
                "com.google.android.documentsui",
                "com.android.documentsui"
        };
        for (String pkg : fileManagers) {
            try {
                Intent i = new Intent(Intent.ACTION_VIEW);
                i.setPackage(pkg);
                i.setDataAndType(folder, "vnd.android.document/directory");
                i.addCategory(Intent.CATEGORY_DEFAULT);
                i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                startActivity(i);
                return;
            } catch (Exception ignored) {
            }
        }
        try {
            Intent i = new Intent(Intent.ACTION_VIEW);
            i.setDataAndType(folder, "vnd.android.document/directory");
            i.addCategory(Intent.CATEGORY_DEFAULT);
            i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            startActivity(i);
            return;
        } catch (Exception ignored) {
        }
        // 最后退回下载列表。
        try {
            startActivity(new Intent(android.app.DownloadManager.ACTION_VIEW_DOWNLOADS));
        } catch (Exception ignored) {
            Toast.makeText(this,
                    "文件在「下载/Huawei Share」", Toast.LENGTH_LONG).show();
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
            Toast.makeText(this, "打不开文件选择器：" + e,
                    Toast.LENGTH_LONG).show();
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
            Toast.makeText(this, "没有可用设备，先让电脑端打开华为分享",
                    Toast.LENGTH_LONG).show();
            return;
        }
        final Bridge.Peer chosen = target;
        Transfer.sendFiles(this, chosen, uris, (ok, message) -> runOnUiThread(() -> {
            Toast.makeText(this, message,
                    Toast.LENGTH_LONG).show();
            History.add(this, "发", message);
            renderHistory();
        }));
    }

    private Bridge.Peer firstTarget() {
        String preferredHost = Prefs.defaultSendHost(this);
        if (preferredHost != null && !preferredHost.isEmpty()) {
            for (Bridge.Peer p : peers) {
                if (p.online && p.accepts && p.port > 0 && preferredHost.equals(p.host)) {
                    return p;
                }
            }
        }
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

        for (Bridge.Peer p : shown) {
            LinearLayout card = new LinearLayout(this);
            card.setOrientation(LinearLayout.HORIZONTAL);
            card.setBackgroundResource(p.canSend() ? R.drawable.bg_card : R.drawable.bg_card_off);
            card.setPadding(dp(14), dp(14), dp(14), dp(14));
            card.setGravity(Gravity.CENTER_VERTICAL);
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
            lp.setMargins(0, dp(8), 0, 0);
            card.setLayoutParams(lp);

            ImageView icon = new ImageView(this);
            icon.setImageResource(p.iconRes());
            LinearLayout.LayoutParams ilp = new LinearLayout.LayoutParams(
                    dp(36), dp(36));
            ilp.rightMargin = dp(12);
            card.addView(icon, ilp);

            LinearLayout texts = new LinearLayout(this);
            texts.setOrientation(LinearLayout.VERTICAL);

            TextView name = new TextView(this);
            boolean isDefault = !Prefs.defaultSendHost(this).isEmpty()
                    && Prefs.defaultSendHost(this).equals(p.host);
            name.setText(isDefault ? p.name + "（默认）" : p.name);
            name.setTextSize(16);
            name.setTypeface(null, Typeface.BOLD);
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
                action.setPadding(0, dp(6), 0, 0);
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
