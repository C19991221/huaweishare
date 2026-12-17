<div align="center">

# 华为分享 · 第三方实现

**让 Windows 与华为 / 鸿蒙设备之间传文件，回到它本该有的样子**

PC 端重写 C# 层与传输引擎 · 安卓端基于 HiShare 协议层重写

[![Platform](https://img.shields.io/badge/Windows-10%201809%2B%20%7C%2011-0078D4?logo=windows)](https://github.com/C19991221/huaweishare)
[![Platform](https://img.shields.io/badge/Android-5.0%2B-3DDC84?logo=android&logoColor=white)](https://github.com/C19991221/huaweishare)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://github.com/C19991221/huaweishare)
[![License](https://img.shields.io/badge/License-PolyForm%20Noncommercial%201.0.0-orange)](LICENSES/HiShare-LICENSE.txt)
[![Release](https://img.shields.io/github/v/release/C19991221/huaweishare?label=Release&color=2ea44f)](https://github.com/C19991221/huaweishare/releases)

</div>

---

## 这是什么

华为的「多屏协同 / 超级终端」把手机和电脑连在一起的能力，在 Windows 上一直缺一个称手的客户端。
这个项目补上了这一块：Windows 与 Android 两端互通，走同一套协议。

**这个项目做了两件事：**

- **PC 端**：C# 界面与交互逻辑整套本仓库自写，界面拉回 Windows 原生的样子。
  协议层用 [HiShare](https://github.com/SoulLinkIly/HiShare)（LCH）的 Rust 实现编译成 `hsharengine.dll`，
  通过自写的 `hse_*` C ABI 封装接入。界面布局定义在自主编译的 `HuaweiShare.pri` 里，
  仓库内没有保留 `.xaml` 源文件，所以布局本身无法从仓库重建，只能改 C# 侧的控件树与交互逻辑。
- **安卓端**：把开源项目 [HiShare](https://github.com/SoulLinkIly/HiShare) 的 Rust 协议层移植到 Android，
  配一套自写的 Java 界面，让手机也能作为接收方参与进来。

两端走的是同一套协议（TCP/UDP 5684），可以互发。

> ⚠️ 这是**个人非商业项目**，不是华为官方产品，**不含任何华为的代码或二进制文件**，
> 与华为没有任何隶属关系。实现思路受若干第三方独立项目启发。
> 使用前请阅读 [LICENSE](LICENSE) 与 [NOTICE.md](NOTICE.md)。

---

## 截图

<div align="center">
<img src="docs/screenshots/pc-main.png" width="520" alt="PC 端主界面">
<img src="docs/screenshots/android-main.png" width="300" alt="安卓端主界面">
<img src="docs/screenshots/android-settings.png" width="300" alt="安卓端设置">
</div>

<div align="center">
<img src="docs/screenshots/android-icons.png" width="720" alt="安卓端设备图标">
</div>

---

## 功能

### 两端都有

- 🔍 **局域网自动发现** —— 同一网段内自动找到对方，不需要配对码，不需要登录账号
- 📤 **双向互传** —— 电脑发手机、手机发电脑，支持多文件队列
- 📋 **传输记录** —— 每台设备的历史收发都留在本地，带时间、方向、文件数和结果
- 🔒 **加密传输** —— 沿用社区整理出的协议信道加密，文件不经过任何服务器

### PC 端额外有

- 📂 **资源管理器右键菜单** —— 右键任意文件 →「华为分享 ▸ 发给 XXX」，一步发出；
  设备列表每 5 秒跟在线设备同步，没有设备时自动收起分隔线
- 🪟 **拖到悬浮窗即发** —— 常驻小窗，把文件拖上去松手，选设备就走
- 📥 **接收目录可配** —— 收件自动落到指定文件夹，可选收完自动打开
- 🔗 **开机自启 / 托盘常驻** —— 平时在托盘里，不占任务栏
- 📶 **移动热点辅助** —— 没路由器时可以直接开热点给手机连
- 🩺 **连接环境自检** —— 一键检查防火墙、网卡、端口占用、同网段设备

### 安卓端额外有

- 📲 **作为接收方** —— 手机开着页面就能被电脑发现并接收文件
- 🎯 **默认发送设备** —— 设置里指定优先发送到哪台设备；它离线时自动改用其他在线设备，首页卡片上会标注「（默认）」
- 🪟 **悬浮窗接收确认** —— 授予悬浮窗权限后，无论停在哪个界面，收到文件都直接弹确认卡片（发送方 / 文件数 / 总大小 / 接收·拒绝），30 秒不答按拒绝；无权限自动退回弹窗 + 通知
- 📌 **常驻后台** —— 前台服务保活并常驻通知栏，息屏也能收
- 🛠 **权限与更新** —— 首页「权限管理 · 悬浮窗 / Root / 检查更新」，支持检查 GitHub Release 新版本
- 🎨 **自绘设备图标** —— 电脑 / 手机 / 平板 / 未知四类，矢量绘制，深色模式自适应
- 📜 **可滚动传输记录** —— 记录多了能上下翻，最新一条始终在底部
- 🔗 **分享入口** —— 从别的 App 分享文件时可以直接选「华为分享」发出去

---

## 安装

### PC 端

下载 **[HuaweiShare-0.3.0-Setup.exe](https://github.com/C19991221/huaweishare/releases/download/v0.3.0/HuaweiShare-0.3.0-Setup.exe)**（72,195,584 字节，MD5 `CF46EA1333C3F0E947B2C808DA211A76`），双击安装。

> 0.3.2 只更新了 Android 端；Windows 安装包仍是 0.3.0（也见 [v0.3.0 Release](https://github.com/C19991221/huaweishare/releases/tag/v0.3.0)）。

- **系统要求**：Windows 10 1809 (17763) 或更高，x64
- **不需要**单独装 .NET 运行时，安装包自带
- 安装到 `%LOCALAPPDATA%\Programs\HuaweiShare`，不写系统目录
- 静默安装：`HuaweiShare-0.3.0-Setup.exe /S`
- 卸载：设置 → 应用，或运行安装目录下的卸载入口

首次启动会引导你装一次资源管理器右键菜单（可选）。装完后在任意文件上右键就能看到「华为分享」。

### 安卓端

下载 **[HuaweiShare-0.3.2-android.apk](https://github.com/C19991221/huaweishare/releases/download/v0.3.2/HuaweiShare-0.3.2-android.apk)**（703,444 字节，MD5 `5AB4FF4DF37EAF379B75226B0144149A`），拷到手机点开安装。

- **系统要求**：Android 5.0 (API 21) 或更高，arm64-v8a
- 首次打开会请求通知权限（建议允许，否则收完文件没有提示）；接收文件不需要存储权限
- 手机与电脑需在**同一局域网**（同一路由器，或电脑开热点让手机连）

---

## 怎么用

1. **两端都打开程序**，电脑端主界面会列出发现的设备，手机端会显示「在线设备 N 台」。
2. **电脑 → 手机**：主界面选文件 → 点设备 → 发送；或者右键文件 →「华为分享 ▸ 发给 XXX」。
3. **手机 → 电脑**：手机端点「点这里发送文件」，选文件、选电脑、发。也可以在「设置 → 选择默认发送设备」里指定首选电脑，之后手机分享时会优先发到它（离线时自动改用其他在线设备）。
4. 传完的记录在「传输记录」里，两端都有。

> 如果互相看不到：先确认在同一网段（`ipconfig` 看电脑 IP，手机 Wi-Fi 详情看 IP，前三段要一样），
> 再检查 Windows 防火墙是否放行了 5684 端口。PC 端菜单「帮助 ▸ 检查连接环境…」会自动查这些。

---

## 仓库结构

```
.
├── src/                      PC 端 C# 源码（WinUI 3）
│   ├── HuaweiShare/              应用层：主窗、悬浮窗、对话框、主题令牌
│   ├── HuaweiShare.Services/     服务层：设备发现、传输、右键菜单、热点、设置
│   └── HuaweiShare.Views/        页面：发送 / 接收 / 历史 / 设置
├── installer/                安装器与卸载器源码（自写，无第三方依赖）
├── android/                  安卓端
│   ├── app/src/main/java/        Java 界面与业务
│   ├── rust/protocol/            协议层（派生自 HiShare）
│   ├── rust/src/bridge.rs        JNI 桥
│   ├── tools/make_icons.ps1      图标生成脚本
│   └── build.ps1                 构建脚本
├── docs/screenshots/         截图
├── LICENSES/                 上游许可证原文与 NOTICE
├── NOTICE.md                 来源、依赖、声明
└── LICENSE                   本项目许可说明
```

---

## 从源码构建

### PC 端

需要 .NET SDK 8.0 与 Windows App SDK 运行时。

先准备一份**运行时目录**（里面有 Windows App SDK / .NET 8 的托管程序集与
`HuaweiShare.pri`），用 `-AppDir` 指向它；`build.ps1` 默认指向
`%LOCALAPPDATA%\Programs\HuaweiShare`。编译时的引用都从那里取。

```powershell
cd src

# 直接编译（脚本会扫源码、收集托管引用、生成 build.rsp、调 csc）
.\build.ps1 -AppDir "$env:LOCALAPPDATA\Programs\HuaweiShare"

# 只生成 build.rsp，不编译
.\build.ps1 -AppDir "$env:LOCALAPPDATA\Programs\HuaweiShare" -RspOnly

# 没装 Roslyn 工具集时，脚本会按 -Roslyn 版本自动从 NuGet 拉
.\build.ps1 -AppDir "$env:LOCALAPPDATA\Programs\HuaweiShare" -Roslyn 4.11.0
```

`build.ps1` 会用 Roslyn 直接调 `csc.exe`，产物是一个 `HuaweiShare.dll`，
替换到运行时目录即可生效。之所以不用 `msbuild`：WinUI 3 的 XAML 编译产物
（`HuaweiShare_XamlTypeInfo`、CsWinRT 帮助类）已经在仓库里，重新生成反而容易冲突。

> XAML 相关的生成代码（`HuaweiShare_XamlTypeInfo/`、`WinRT.HuaweiShare*`）是
> 编译器与 CsWinRT 自动生成的，**不要手改**。

### 安装器

`installer/` 下三个文件，用 .NET Framework 自带的 `csc` 编译即可，没有第三方依赖：

```powershell
# 安装器（Setup.exe，WinForms；payload.zip 与 Uninstall.exe 必须编进程序集资源）
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:HuaweiShare-0.3.0-Setup.exe `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    /resource:payload.zip,payload.zip /resource:Uninstall.exe,Uninstall.exe `
    installer\Setup.cs installer\Uninstaller.cs

# 卸载器
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:Uninstall.exe /r:System.Windows.Forms.dll installer\Uninstaller.cs installer\UninstallMain.cs
```

安装包的做法是把 `payload.zip`（整个运行时目录打成的 zip）用 `/resource:` 嵌进
安装器程序集，程序启动时通过 `Assembly.GetManifestResourceStream("payload.zip")`
读出并解压到 `%LOCALAPPDATA%\Programs\HuaweiShare`。不要把 payload 只追加到 exe 末尾，
那样不会成为 manifest resource，安装时会报「安装包内容缺失（payload）」。
仓库不放 payload，需要自行从运行时目录打包。

### 安卓端

需要 JDK 11、Android SDK（build-tools 36 / platform android-37）、NDK、Rust 工具链。

```powershell
# 全部编（Rust + Java）
.\build.ps1

# 只重编 Java 与资源，跳过 Rust（省时间）
.\build.ps1 -SkipRust

# SDK / NDK 不在默认位置时显式指定
.\build.ps1 -Sdk "D:\Android\Sdk" -NdkBin "D:\Android\Sdk\ndk\27.0.12077973\toolchains\llvm\prebuilt\windows-x86_64\bin"
```

脚本会依次跑 `aapt2` → `javac` → `d8` → `zipalign` → `apksigner`，
产物是签好名的 APK。SDK 路径会依次从 `-Sdk`、`ANDROID_HOME`、`ANDROID_SDK_ROOT`、
`%LOCALAPPDATA%\Android\Sdk` 查找；NDK 同理。

> 注意：`javac` **不能**用 `-bootclasspath android.jar`，
> 那样会把 `java.lang.invoke.LambdaMetafactory` 挡掉，所有 lambda 都编不过。
> 正确做法是把 `android.jar` 放进 `-classpath`，让 lambda 的元工厂来自 JDK。

---

## 已知限制

- **协议是逆向整理出来的**，不是华为公开的接口。华为若改动协议，两端都可能失效。
- 目前只支持**同一局域网**。跨网段、跨 NAT 不通。
- 安卓端只编了 `arm64-v8a`，32 位设备与 x86 模拟器装不上。
- PC 端界面布局定义在自主编译的 `HuaweiShare.pri` 中、仓库未保留 `.xaml` 源文件，改布局需要重新生成 `.pri`。
- 右键菜单依赖 `HKCU\Software\Classes`，只对当前用户生效。

---

## 来源与许可

**这个项目的代码不是全部从零写的**，来源必须说清楚：

| 部分 | 来源 | 许可 |
|---|---|---|
| PC 端界面与逻辑 | 本项目编写；布局定义在自主编译的 `HuaweiShare.pri` 中 | PolyForm Noncommercial 1.0.0 |
| PC 端传输引擎 | 本项目以 HiShare 1.8.6 协议层编译的 Rust 动态库 + 自写 `hse_*` C ABI 封装 | PolyForm Noncommercial 1.0.0 |
| 安卓端协议层 | 派生自 [HiShare](https://github.com/SoulLinkIly/HiShare) 1.8.6（作者 LCH） | PolyForm Noncommercial 1.0.0 |
| 安卓端界面 / JNI 桥 | 本项目自写 | PolyForm Noncommercial 1.0.0 |
| 安装器 | 本项目自写 | PolyForm Noncommercial 1.0.0 |

**Required Notice：**

```
Required Notice: Copyright (c) 2026 LCH (https://github.com/SoulLinkIly/HiShare)
```

- 许可证原文：[`LICENSES/HiShare-LICENSE.txt`](LICENSES/HiShare-LICENSE.txt)
- 逐项来源说明：[`NOTICE.md`](NOTICE.md)
- 使用边界：[`LICENSE`](LICENSE)

一句话：**个人、学习、研究、非营利——随便用；商业用途请先联系授权。**

---

## 致谢

- **[LCH](https://github.com/SoulLinkIly/HiShare)** —— HiShare 作者。没有他整理出的协议实现，
  安卓端无从谈起。这份工作值得被更多人看到。
- **[PolyForm Project](https://polyformproject.org/)** —— 许可证文本。
- **微软 / .NET Foundation** —— Windows App SDK、WinUI 3、.NET 运行时。
- **Rust 生态的维护者们** —— `aes-gcm`、`rsa`、`sha2`、`serde_json` 等库。

---

<div align="center">

**华为分享 · 第三方实现** 不是华为官方产品，与华为技术有限公司无隶属关系，
也不包含任何华为的代码或二进制文件。

</div>
