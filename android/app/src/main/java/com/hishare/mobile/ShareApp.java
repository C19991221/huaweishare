package com.hishare.mobile;

import android.app.Application;

public class ShareApp extends Application {
    @Override
    public void onCreate() {
        super.onCreate();
        // 初始化会读密钥、开 UDP/TCP 端口，放到后台线程，别拖慢冷启动。
        // 初始化完成后必须启动泵——进程可能是被前台服务拉起来的，
        // 那种情况下没有 Activity，没人处理事件，文件就发布不出去。
        new Thread(() -> {
            ShareCore.bootstrap(this);
            BridgePump.start(this);
        }, "hishare-boot").start();
    }
}
