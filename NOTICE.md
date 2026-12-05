# NOTICE —— 来源、依赖与声明

本项目的代码**不是从零写的**。为了把来源交代清楚，这份文件逐项列明：哪些是别人写的、
哪些是本项目改的、许可证是什么、需要随附哪些声明。分发本项目时请连同本文件与
`LICENSES/` 目录一起提供。

---

## 一、上游项目

### HiShare（协议层来源）

| 项 | 内容 |
|---|---|
| 项目 | HiShare |
| 作者 | LCH |
| 地址 | <https://github.com/SoulLinkIly/HiShare> |
| 派生时所依据的版本 | 1.8.6 |
| 许可证 | PolyForm Noncommercial License 1.0.0 |
| 许可证原文 | [`LICENSES/HiShare-LICENSE.txt`](LICENSES/HiShare-LICENSE.txt) |
| 上游 NOTICE | [`LICENSES/HiShare-NOTICE.md`](LICENSES/HiShare-NOTICE.md) |
| 商业授权联系 | 404979408@qq.com |

**Required Notice（必须原样保留）：**

```
Required Notice: Copyright (c) 2026 LCH (https://github.com/SoulLinkIly/HiShare)
```

上游 HiShare 是纯 Rust 实现的华为分享互操作性客户端（一个 exe 双击即用，
不依赖 .NET / VC++ / Python 运行时），通过 TCP 5684 传文件、UDP 5684 发现设备。
它通过与本机自有设备正常通信整理协议，不含第三方源码、二进制、固件、证书私钥、
真实抓包或任何个人数据，也不包含绕过授权校验的功能。

### 华为官方「华为分享」

PC 端在原官方 Windows 客户端基础上修改，官方组件的著作权归华为技术有限公司。
详见 [`LICENSE`](LICENSE) 第 1 节。

---

## 二、本项目的两部分各自用了什么

### PC 端（`src/`、`installer/`）

| 层次 | 来源 |
|---|---|
| 传输引擎 `hsharengine.dll` | 华为官方「华为分享」安装包自带，**未修改二进制** |
| 界面与逻辑 `src/HuaweiShare.*` | 本项目在官方程序集基础上修复 / 增强 |
| 安装器 `installer/` | 本项目完全自写 |
| XAML 类型信息、CsWinRT 帮助类 | 由 XAML 编译器与 CsWinRT 自动生成，非手写 |

运行时依赖：

| 组件 | 版本 | 许可证 |
|---|---|---|
| Windows App SDK / WinUI 3 | 1.8 | MIT（微软） |
| .NET 运行时 | 8.0（自包含） | MIT（.NET Foundation） |
| CommunityToolkit.Mvvm | 8.x | MIT（.NET Foundation） |

### 安卓端（`android/`）

| 层次 | 来源 |
|---|---|
| Rust 协议层 `android/rust/protocol/` | **派生自 HiShare 1.8.6**，为 Android 补齐网卡枚举、时区、目录与剪贴板注入，并 cfg 掉桌面端专用模块 |
| JNI 桥 `android/rust/src/bridge.rs` | 本项目自写 |
| Java 界面与业务 `android/app/src/main/java/` | 本项目自写 |
| 设备图标矢量图 | 本项目自绘 |

Rust 依赖（全部为 MIT 或 Apache-2.0 双许可，无 copyleft）：

`aes-gcm 0.10`、`aes 0.8`、`generic-array 0.14`、`sha2 0.10`、`sha1 0.10`、
`hmac 0.12`、`rsa 0.9`、`rand 0.8`、`serde_json 1`、`base64 0.22`、`jni 0.21`；
Windows 平台额外使用 `windows-sys 0.59`。

---

## 三、许可证与使用边界

本项目整体沿用上游的 **PolyForm Noncommercial License 1.0.0**。

- ✅ 个人使用、学习、研究、非营利组织内部使用：免费。
- ❌ 商业用途需另行授权，包括但不限于：公司内部日常使用、随硬件出货、
  作为 SaaS 提供服务、交付给客户、以收费方式提供支持。
  本项目作者与上游作者（LCH）的授权需分别取得。
- 任何再分发都必须保留 `Required Notice` 行与许可证原文（或原文 URL）。

---

## 四、商标与隶属声明

华为、鸿蒙、HarmonyOS 是华为技术有限公司的商标；iPad、iPhone 是 Apple Inc. 的商标。

本项目是独立第三方开发的互操作性实现，与华为技术有限公司、Apple Inc.
**没有任何隶属、赞助或合作关系**，也未获得其认可。

---

## 五、隐私

- 程序不向任何第三方服务器发送数据；设备发现与文件传输都在局域网内完成。
- 不采集遥测、不写入用户画像。
- 运行日志仅保存在本机 `%TEMP%\hshare-ui.log`，可由用户在菜单里查看或删除。
- 安卓端申请的网络、存储权限仅用于设备发现与文件收发。

---

## 六、致谢

- **LCH** —— HiShare 作者，没有这个项目安卓端无从谈起。
- **PolyForm Project** —— 许可证文本。
- **.NET Foundation / 微软** —— Windows App SDK、WinUI 3、.NET 运行时。
- **Rust 生态的各位维护者** —— 加密与序列化库。