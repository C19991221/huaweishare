package com.hishare.mobile;

import android.content.Context;
import android.graphics.PixelFormat;
import android.os.Build;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.util.Log;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowManager;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.TextView;

/**
 * 全局悬浮提示：用 SYSTEM_ALERT_WINDOW 把「接收确认」「安装包就绪」这类弹窗
 * 直接画在所有应用 / 桌面之上。
 *
 * <p>没有悬浮窗权限（或 Android 6.0 以下）时返回 false，调用方退回
 * Activity / 通知，不影响原有链路。
 */
final class OverlayPrompt {
    private static final String TAG = "OverlayPrompt";

    private static final Handler ui = new Handler(Looper.getMainLooper());
    private static FrameLayout current;
    private static WindowManager wm;
    private static int currentIncomingId = 0;

    private OverlayPrompt() {}

    static boolean canDraw(Context context) {
        if (Build.VERSION.SDK_INT < 23) {
            return false;
        }
        try {
            return Settings.canDrawOverlays(context.getApplicationContext());
        } catch (Throwable t) {
            return false;
        }
    }

    private static int overlayType() {
        return Build.VERSION.SDK_INT >= 26
                ? WindowManager.LayoutParams.TYPE_APPLICATION_OVERLAY
                : WindowManager.LayoutParams.TYPE_PHONE;
    }

    private static int dp(Context c, float v) {
        return (int) (v * c.getResources().getDisplayMetrics().density + 0.5f);
    }

    /** 接收确认悬浮窗。成功显示返回 true。 */
    static boolean showIncoming(final Context app, final int id, final String name,
                                final int count, final long bytes) {
        if (!canDraw(app)) {
            return false;
        }
        final Context ctx = app.getApplicationContext();
        ui.post(() -> {
            dismissInternal(false);
            try {
                LinearLayout card = new LinearLayout(ctx);
                card.setOrientation(LinearLayout.VERTICAL);
                card.setBackgroundResource(R.drawable.bg_overlay_card);
                int pad = dp(ctx, 22);
                card.setPadding(pad, pad, pad, dp(ctx, 18));

                TextView title = new TextView(ctx);
                title.setText(name + " 想发送文件");
                title.setTextSize(18);
                title.setTypeface(null, android.graphics.Typeface.BOLD);
                title.setTextColor(0xFF101418);
                card.addView(title);

                TextView detail = new TextView(ctx);
                detail.setText(count + " 个文件 · " + Incoming.humanSize(bytes));
                detail.setTextSize(15);
                detail.setTextColor(0xFF3A4250);
                detail.setPadding(0, dp(ctx, 8), 0, 0);
                card.addView(detail);

                TextView hint = new TextView(ctx);
                hint.setText("接收后会保存到「下载 / Huawei Share」。此窗口在所有界面之上显示。");
                hint.setTextSize(12);
                hint.setTextColor(0xFF8A93A0);
                hint.setPadding(0, dp(ctx, 10), 0, 0);
                card.addView(hint);

                LinearLayout buttons = new LinearLayout(ctx);
                buttons.setOrientation(LinearLayout.HORIZONTAL);
                buttons.setPadding(0, dp(ctx, 18), 0, 0);

                TextView reject = makeButton(ctx, "拒绝", R.drawable.bg_overlay_reject, 0xFF3A4250);
                LinearLayout.LayoutParams rlp = new LinearLayout.LayoutParams(
                        0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
                buttons.addView(reject, rlp);

                TextView accept = makeButton(ctx, "接收", R.drawable.bg_overlay_accept, 0xFFFFFFFF);
                LinearLayout.LayoutParams alp = new LinearLayout.LayoutParams(
                        0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
                alp.setMarginStart(dp(ctx, 10));
                buttons.addView(accept, alp);
                card.addView(buttons);

                final FrameLayout root = new FrameLayout(ctx);
                root.setBackgroundColor(0x8A0B1220);
                root.setClickable(true);
                root.setOnClickListener(v -> { /* 吃掉点击，避免透传到底下应用 */ });
                int margin = dp(ctx, 28);
                FrameLayout.LayoutParams clp = new FrameLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT,
                        Gravity.CENTER);
                clp.setMargins(margin, 0, margin, 0);
                root.addView(card, clp);

                reject.setOnClickListener(v -> {
                    dismissInternal(true);
                    Incoming.answer(ctx, id, false);
                });
                accept.setOnClickListener(v -> {
                    dismissInternal(true);
                    Incoming.answer(ctx, id, true);
                });

                showWindow(ctx, root, true);
                currentIncomingId = id;
                // Rust 侧 30 秒超时，这里同步收掉悬浮窗，避免一直挂在屏幕上。
                ui.postDelayed(() -> {
                    if (currentIncomingId == id && current != null) {
                        dismissInternal(false);
                        Incoming.answer(ctx, id, false);
                    }
                }, 30000);
            } catch (Throwable t) {
                Log.w(TAG, "显示接收悬浮窗失败", t);
            }
        });
        return true;
    }

    /** 通用悬浮提示（安装包就绪等）。按钮回调在 UI 线程。 */
    static boolean showNotice(final Context app, final String titleText, final String detailText,
                              final String actionText, final Runnable onAction) {
        if (!canDraw(app)) {
            return false;
        }
        final Context ctx = app.getApplicationContext();
        ui.post(() -> {
            dismissInternal(false);
            try {
                LinearLayout card = new LinearLayout(ctx);
                card.setOrientation(LinearLayout.VERTICAL);
                card.setBackgroundResource(R.drawable.bg_overlay_card);
                int pad = dp(ctx, 22);
                card.setPadding(pad, pad, pad, dp(ctx, 18));

                TextView title = new TextView(ctx);
                title.setText(titleText);
                title.setTextSize(17);
                title.setTypeface(null, android.graphics.Typeface.BOLD);
                title.setTextColor(0xFF101418);
                card.addView(title);

                TextView detail = new TextView(ctx);
                detail.setText(detailText);
                detail.setTextSize(14);
                detail.setTextColor(0xFF3A4250);
                detail.setPadding(0, dp(ctx, 8), 0, 0);
                card.addView(detail);

                LinearLayout buttons = new LinearLayout(ctx);
                buttons.setOrientation(LinearLayout.HORIZONTAL);
                buttons.setPadding(0, dp(ctx, 18), 0, 0);

                TextView ignore = makeButton(ctx, "忽略", R.drawable.bg_overlay_reject, 0xFF3A4250);
                buttons.addView(ignore, new LinearLayout.LayoutParams(
                        0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

                TextView action = makeButton(ctx, actionText == null ? "完成" : actionText,
                        R.drawable.bg_overlay_accept, 0xFFFFFFFF);
                LinearLayout.LayoutParams alp = new LinearLayout.LayoutParams(
                        0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
                alp.setMarginStart(dp(ctx, 10));
                buttons.addView(action, alp);
                card.addView(buttons);

                final FrameLayout root = new FrameLayout(ctx);
                root.setBackgroundColor(0x8A0B1220);
                root.setClickable(true);
                root.setOnClickListener(v -> { });
                int margin = dp(ctx, 28);
                FrameLayout.LayoutParams clp = new FrameLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT,
                        Gravity.CENTER);
                clp.setMargins(margin, 0, margin, 0);
                root.addView(card, clp);

                ignore.setOnClickListener(v -> dismissInternal(true));
                action.setOnClickListener(v -> {
                    dismissInternal(true);
                    if (onAction != null) {
                        try {
                            onAction.run();
                        } catch (Throwable t) {
                            Log.w(TAG, "悬浮提示回调失败", t);
                        }
                    }
                });

                showWindow(ctx, root, true);
            } catch (Throwable t) {
                Log.w(TAG, "显示通用悬浮提示失败", t);
            }
        });
        return true;
    }

    private static TextView makeButton(Context ctx, String text, int bgRes, int color) {
        TextView tv = new TextView(ctx);
        tv.setText(text);
        tv.setTextSize(15);
        tv.setTextColor(color);
        tv.setGravity(Gravity.CENTER);
        tv.setBackgroundResource(bgRes);
        tv.setPadding(0, dp(ctx, 12), 0, dp(ctx, 12));
        tv.setClickable(true);
        tv.setFocusable(true);
        return tv;
    }

    private static void showWindow(Context ctx, View view, boolean focusable) {
        if (wm == null) {
            wm = (WindowManager) ctx.getSystemService(Context.WINDOW_SERVICE);
        }
        if (wm == null) {
            return;
        }
        WindowManager.LayoutParams lp = new WindowManager.LayoutParams(
                WindowManager.LayoutParams.MATCH_PARENT,
                WindowManager.LayoutParams.MATCH_PARENT,
                overlayType(),
                WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN
                        | WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS,
                PixelFormat.TRANSLUCENT);
        lp.gravity = Gravity.CENTER;
        if (!focusable) {
            lp.flags |= WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE;
        }
        try {
            wm.addView(view, lp);
            current = (FrameLayout) view;
        } catch (Throwable t) {
            Log.w(TAG, "添加悬浮窗失败", t);
            current = null;
        }
    }

    /** 外部（通知 / Activity 已作答）同步收掉悬浮窗。 */
    static void dismissIncoming(int id) {
        ui.post(() -> {
            if (currentIncomingId == id) {
                dismissInternal(true);
            }
        });
    }

    /** 只移除窗口，不触发 answer。 */
    private static void dismissInternal(boolean clearIncomingId) {
        if (wm != null && current != null) {
            try {
                wm.removeViewImmediate(current);
            } catch (Throwable ignored) {
            }
        }
        current = null;
        if (clearIncomingId) {
            currentIncomingId = 0;
        }
    }

    static void dismissAll() {
        ui.post(() -> dismissInternal(true));
    }
}
