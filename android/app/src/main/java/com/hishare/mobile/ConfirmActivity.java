package com.hishare.mobile;

import android.app.Activity;
import android.content.Intent;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;

/**
 * 「某某想给你发文件」的系统对话框。
 *
 * <p>用 {@code Theme.Material.Dialog} 而不是自定义样式：用户要的就是
 * 「系统原生那种悬浮窗」，跟着系统主题走，浅色深色都由 ROM 决定，
 * 不额外画卡片，也不继承 App 的 NoActionBar 主题。
 *
 * <p>三个出口都会写回裁决：同意按钮、拒绝按钮、返回键 / 点外部。
 * 超时不在这一层处理——Rust 侧等 30 秒没答复就自己按拒绝走，
 * 这里如果也被动关掉，下一个 {@code confirm} 事件会带新 id 重新弹出。
 */
public class ConfirmActivity extends Activity {
    private int id;
    private boolean answered = false;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        Intent it = getIntent();
        id = it.getIntExtra(Incoming.EXTRA_ID, 0);
        if (id == 0 || id != Incoming.pendingId()) {
            // 过期的弹窗：用户从通知栏点进来时这一单可能已经被处理掉了。
            finish();
            return;
        }

        String name = it.getStringExtra(Incoming.EXTRA_NAME);
        int count = it.getIntExtra(Incoming.EXTRA_COUNT, 0);
        long bytes = it.getLongExtra(Incoming.EXTRA_BYTES, 0);
        if (name == null || name.isEmpty()) {
            name = "附近的一台设备";
        }

        float d = getResources().getDisplayMetrics().density;
        int pad = (int) (20 * d);

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(pad, pad, pad, (int) (12 * d));

        TextView title = new TextView(this);
        title.setText(name + " 想发送文件");
        title.setTextSize(18);
        title.setTypeface(null, android.graphics.Typeface.BOLD);
        root.addView(title);

        TextView detail = new TextView(this);
        detail.setText(count + " 个文件 · " + Incoming.humanSize(bytes));
        detail.setTextSize(15);
        detail.setPadding(0, (int) (8 * d), 0, 0);
        root.addView(detail);

        TextView hint = new TextView(this);
        hint.setText("接收后会保存到「下载 / Huawei Share」。");
        hint.setTextSize(13);
        hint.setAlpha(0.6f);
        hint.setPadding(0, (int) (14 * d), 0, 0);
        root.addView(hint);

        LinearLayout buttons = new LinearLayout(this);
        buttons.setOrientation(LinearLayout.HORIZONTAL);
        buttons.setGravity(Gravity.END);
        buttons.setPadding(0, (int) (22 * d), 0, 0);

        Button reject = new Button(this);
        reject.setText("拒绝");
        reject.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                finishWith(false);
            }
        });
        buttons.addView(reject, new LinearLayout.LayoutParams(
                0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));

        Button accept = new Button(this);
        accept.setText("接收");
        accept.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                finishWith(true);
            }
        });
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
                0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        lp.setMarginStart((int) (8 * d));
        buttons.addView(accept, lp);

        root.addView(buttons);
        setContentView(root);

        // 对话框宽度别铺满整屏，跟系统弹窗一致。
        if (getWindow() != null) {
            int w = (int) (getResources().getDisplayMetrics().widthPixels * 0.86);
            getWindow().setLayout(w, ViewGroup.LayoutParams.WRAP_CONTENT);
        }
    }

    private void finishWith(boolean accept) {
        if (answered) {
            return;
        }
        answered = true;
        Incoming.answer(getApplicationContext(), id, accept);
        finish();
    }

    @Override
    public void onBackPressed() {
        // 返回键等同拒绝：别让对端干等 30 秒。
        finishWith(false);
    }

    @Override
    protected void onDestroy() {
        super.onDestroy();
        // 被划掉 / 系统回收也算拒绝，理由同上。
        if (!answered && !isChangingConfigurations()) {
            finishWith(false);
        }
    }
}
