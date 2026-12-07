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

### 与华为的关系

本项目**不是**华为官方产品，**也不包含任何华为的代码或二进制文件**。
交付包内 260 个可执行与资源文件的签名者只有 Microsoft、.NET Foundation 与
Community Toolkit，无一个是华为签名；全部文件中也没有华为的版权声明字符串。

本项目的实现**受若干第三方独立项目的思路与协议整理工作启发**——
协议本身是社区通过观察设备间正常通信整理出的互操作性实现，而非华为公开的接口。
其中协议层代码直接派生自开源项目 HiShare（作者 LCH），见上节。

华为、鸿蒙、HarmonyOS 等名称仅在**描述兼容对象**时使用，不表示隶属或授权关系。

### 界面资源 `HuaweiShare.pri`

`HuaweiShare.pri` 是**本项目自己编译**的预编译 XAML 资源（1.3 MB，内含
`TitleText`、`SendButton`、`DeviceNameBox`、`MenuButton`、`themeresources.xbf` 等
本项目定义的控件与主题），**不是任何第三方的资源包**。

之所以以二进制 `.pri` 而非 `.xaml` 源码形式存在，是因为仓库内没有保留 `.xaml`
源文件（见 [`src/build.ps1`](src/build.ps1) 第 8–9 行）；这意味着**界面布局本身
无法从仓库重建**，只能改 C# 侧的控件树与交互逻辑。

见 [`LICENSE`](LICENSE) 第 0、1 节。

---

## 二、本项目的两部分各自用了什么

### PC 端（`src/`、`installer/`）

| 层次 | 来源 |
|---|---|
| 传输引擎 `hsharengine.dll` | **本项目以 HiShare 1.8.6 的 Rust 协议层编译**的动态库（见上节）；`hse_*` C ABI 封装层亦为本项目编写。不是任何官方安装包里的文件 |
| 界面与逻辑 `src/HuaweiShare.*` | 本项目编写；界面布局定义在自主编译的 `HuaweiShare.pri` 中 |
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