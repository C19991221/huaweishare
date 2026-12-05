//! Android 端 JNI 封装：把 `hishare` 协议层暴露给 Java。
//!
//! 设计约定：
//! - Java 侧只做 UI 与系统权限（WiFi 地址、通知、剪贴板、文件选择），
//!   协议、加密、发现、传输全部留在 Rust，避免两边逻辑漂移。
//! - 所有跨语言调用都返回 JSON 字符串（UTF-8），Java 用 `JSONObject` 解析，
//!   避免 JNI 局部引用爆炸和复杂对象映射。
//! - 长任务一律在 Rust 线程里跑，进度通过轮询 `nativePoll()` 拿，不反向回调 Java。

mod bridge;

pub use bridge::*;
