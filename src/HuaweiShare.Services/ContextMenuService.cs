using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace HuaweiShare.Services;

/// <summary>
/// 资源管理器右键菜单「华为分享」的注册与维护。
///
/// 形状（所有在线设备收进一个级联子菜单里，顶层只留一条）：
/// <code>
/// 华为分享  ▸
///   ├ 选择设备…
///   ├ ────────────
///   ├ 发给 Pixel 7（手机）
///   └ 发给 MatePad（平板）
/// </code>
///
/// 三个历史坑（都踩过，别再踩）：
/// 1. 命令行必须是 <c>"%1"</c>。写成 <c>"*"</c> 的话资源管理器不会替换它，
///    进程收不到任何文件，右键等于没反应。
/// 2. command 子键里不能留空的 <c>DelegateExecute</c>。它会让 shell 去
///    CoCreateInstance 一个空 CLSID，失败后整条菜单项静默消失。
/// 3. 级联子菜单只有 <c>SubCommands=""</c> + 嵌套 shell 是不够的——
///    实测在 Win10 19045 上能画出箭头，但子项名字全是空的。
///    正确做法是 <c>ExtendedSubCommandsKey</c> 指向一个
///    <c>HKCU\Software\Classes\&lt;名字&gt;\shell\...</c> 的键，
///    子项用 <c>MUIVerb</c> 命名。
/// </summary>
public static class ContextMenuService
{
	/// <summary>文件、文件夹、桌面空白处各挂一份。</summary>
	private static readonly string[] Targets = new string[2] { "*", "Directory" };

	/// <summary>
	/// 级联子菜单的子项定义放在这里（<c>HKCU\Software\Classes\HuaweiShareMenu\shell</c>）。
	/// ExtendedSubCommandsKey 的值是相对 HKCR 的路径，不带 Software\Classes 前缀。
	/// </summary>
	private const string CascadeKey = "HuaweiShareMenu";

	private const string MenuTitle = "华为分享";

	/// <summary>上次写进注册表的设备清单指纹，没变就不重写，免得菜单闪烁。</summary>
	private static string? _deviceSignature = null;

	/// <summary>诊断用日志回调，由 MainWindow 挂上（写 hshare-ui.log）。</summary>
	public static Action<string>? LogSink;

	private static void Log(string message)
	{
		try
		{
			LogSink?.Invoke(message);
		}
		catch
		{
		}
	}

	public static bool IsInstalled
	{
		get
		{
			foreach (string text in Targets)
			{
				using RegistryKey? registryKey = Registry.CurrentUser.OpenSubKey("Software\\Classes\\" + text + "\\shell\\HuaweiShare.Send");
				if (registryKey != null)
				{
					return true;
				}
			}
			return false;
		}
	}

	public static bool IsCurrent
	{
		get
		{
			string text = FindExe();
			if (text == null)
			{
				return false;
			}
			foreach (string text2 in Targets)
			{
				using RegistryKey? registryKey = Registry.CurrentUser.OpenSubKey("Software\\Classes\\" + text2 + "\\shell\\HuaweiShare.Send");
				if (registryKey == null)
				{
					return false;
				}
				// 必须是级联、且指向我们自己那份子项定义。
				if (registryKey.GetValue("ExtendedSubCommandsKey") as string != CascadeKey)
				{
					return false;
				}
				if (registryKey.GetValue("MUIVerb") as string != MenuTitle)
				{
					return false;
				}
			}
			// 「选择设备…」这一项始终在，它是唯一无条件可用的入口。
			using RegistryKey? pick = Registry.CurrentUser.OpenSubKey("Software\\Classes\\" + CascadeKey + "\\shell\\" + PickKey + "\\command");
			if (pick?.GetValue("") is not string value || !value.Contains(text, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>子菜单里「选择设备」那一项用的键名，别和设备键名撞。</summary>
	private const string PickKey = "00-choose";

	/// <summary>
	/// 老版本留下的坏菜单（根键上直接挂 command，命令行是字面量 <c>"*"</c>，
	/// 或者平铺了一堆 HuaweiShare.D00）。检测到就说明必须迁移。
	/// </summary>
	public static bool HasLegacy
	{
		get
		{
			foreach (string text in Targets)
			{
				using (RegistryKey? legacy = Registry.CurrentUser.OpenSubKey("Software\\Classes\\" + text + "\\shell\\HuaweiShare\\command"))
				{
					if (legacy != null)
					{
						return true;
					}
				}
				// 平铺设备项（HuaweiShare.D00/D01/…）也是旧版，要收进子菜单。
				using RegistryKey? shell = Registry.CurrentUser.OpenSubKey("Software\\Classes\\" + text + "\\shell");
				if (shell != null)
				{
					foreach (string name in shell.GetSubKeyNames())
					{
						if (name.StartsWith("HuaweiShare.D", StringComparison.Ordinal))
						{
							return true;
						}
					}
				}
			}
			return false;
		}
	}

	/// <summary>按当前状态重建整套菜单（含「选择设备…」）。</summary>
	public static void Install()
	{
		string text = FindExe();
		if (text == null)
		{
			throw new InvalidOperationException("找不到 HuaweiShare.exe，请先构建项目");
		}
		string icon = FindMenuIcon() ?? text;
		foreach (string target in Targets)
		{
			string root = "Software\\Classes\\" + target + "\\shell\\";
			// 老版本的写法（直接挂 command / 平铺设备项）全部清掉再重建。
			TryDeleteSubKeyTree(root + "HuaweiShare");
			TryDeleteSubKeyTree(root + "HuaweiShare.Send");
			foreach (string name in DeviceKeyNames())
			{
				TryDeleteSubKeyTree(root + name);
			}
			using RegistryKey cascade = Registry.CurrentUser.CreateSubKey(root + "HuaweiShare.Send")
				?? throw new InvalidOperationException("无法创建菜单项");
			// MUIVerb + ExtendedSubCommandsKey 才是可靠的级联（见类注释）。
			// Icon 挂在父项上，子项沿用父项图标。
			cascade.SetValue("MUIVerb", MenuTitle, RegistryValueKind.String);
			cascade.SetValue("ExtendedSubCommandsKey", CascadeKey, RegistryValueKind.String);
			cascade.SetValue("Icon", icon, RegistryValueKind.String);
			// 「在桌面和资源管理器里都显示」；不加这个，Win11 要把菜单项折进
			// 「显示更多选项」里。
			cascade.SetValue("MultiSelectModel", "Player", RegistryValueKind.String);
		}
		RebuildCascadeItems(text, icon, null);
		// 置 null 而不是 ""：空指纹代表「此刻一台可用设备都没有」，
		// 若冷启动时它也等于初值、而注册表里还留着上次的 02-dev，
		// 就会因为「没变化」直接 return，旧设备项永远清不掉。
		_deviceSignature = null;
	}

	/// <summary>
	/// 按当前在线设备重写级联子菜单。
	/// 设备清单没变化就直接返回，避免每 5 秒抖一次注册表（菜单会闪、会被打断）。
	/// </summary>
	public static void RefreshDevices(IReadOnlyList<DeviceInfo> devices)
	{
		string? exe = FindExe();
		if (exe == null)
		{
			return;
		}
		List<DeviceInfo> usable = new List<DeviceInfo>();
		StringBuilder sig = new StringBuilder();
		StringBuilder why = new StringBuilder();
		foreach (DeviceInfo d in devices)
		{
			// 只列真的能发的：在线、愿意收、端口正常。
			// 列出来却发不出去，比不列出来更让人困惑。
			if (!d.IsOnline || !d.Accepts || d.Port <= 0 || string.IsNullOrEmpty(d.Ip))
			{
				why.Append('[').Append(d.Name).Append(" online=").Append(d.IsOnline)
					.Append(" accepts=").Append(d.Accepts).Append(" port=").Append(d.Port)
					.Append(" ip=").Append(d.Ip).Append("] ");
				continue;
			}
			usable.Add(d);
			sig.Append(d.Name).Append('@').Append(d.Address).Append(';');
		}
		if (why.Length > 0)
		{
			Log("菜单设备过滤: " + why.ToString().Trim());
		}
		if (usable.Count > 8)
		{
			usable.RemoveRange(8, usable.Count - 8);
		}
		string signature = sig.ToString();
		// 指纹相同就跳过，避免每 5 秒重写注册表（菜单会闪、会被打断）。
		// 但「还没写过」必须是 null 而不是 ""：空指纹本身就代表
		// 「一台可用设备都没有」，这是要写进注册表的合法状态（清空设备项），
		// 若用 "" 当未初始化，冷启动时 02-dev 会一直赖着不走。
		if (_deviceSignature != null && signature == _deviceSignature)
		{
			return;
		}
		try
		{
			RebuildCascadeItems(exe, FindMenuIcon() ?? exe, usable);
			// 如果级联菜单本身还不存在（用户没装过），顺手补上，
			// 否则设备项写进了一个没人引用的键里，菜单上看不到。
			if (!IsCurrent)
			{
				Install();
			}
			_deviceSignature = signature;
			Log("右键菜单已更新设备项: " + (signature.Length == 0 ? "(无)" : signature));
		}
		catch (Exception ex)
		{
			// 注册表偶发占用失败不该影响主流程，下个周期再试。
			Log("右键菜单更新失败: " + ex.GetType().Name + " " + ex.Message);
		}
	}

	/// <summary>
	/// 重写 <c>HKCU\Software\Classes\HuaweiShareMenu\shell</c> 下的子项：
	/// 第一项固定是「选择设备…」，其余是在线设备。
	/// <paramref name="devices"/> 为 null 表示「只建菜单骨架、设备后面再填」。
	/// </summary>
	private static void RebuildCascadeItems(string exe, string icon, IReadOnlyList<DeviceInfo>? devices)
	{
		string baseShell = "Software\\Classes\\" + CascadeKey + "\\shell";
		TryDeleteSubKeyTree("Software\\Classes\\" + CascadeKey);
		using (RegistryKey shell = Registry.CurrentUser.CreateSubKey(baseShell)
			?? throw new InvalidOperationException("无法创建级联菜单容器"))
		{
			// 「选择设备…」永远第一条：它是唯一不依赖在线设备列表的入口。
			using (RegistryKey pick = shell.CreateSubKey(PickKey) ?? throw new InvalidOperationException("无法创建选择设备项"))
			{
				pick.SetValue("MUIVerb", "选择设备…", RegistryValueKind.String);
				pick.SetValue("Icon", icon, RegistryValueKind.String);
				pick.SetValue("MultiSelectModel", "Player", RegistryValueKind.String);
				using RegistryKey cmd = pick.CreateSubKey("command") ?? throw new InvalidOperationException("无法创建 command 子键");
				// 带 --pick：不管之前选过哪台，都弹选择框重新选。
				cmd.SetValue("", "\"" + exe + "\" " + Ipc.PickMarker + " \"%1\"", RegistryValueKind.String);
				cmd.DeleteValue("DelegateExecute", throwOnMissingValue: false);
			}
			// 这里绝对不能再插「分隔项」。
			// ExtendedSubCommandsKey 走的是 shell 的静态子命令表，它：
			//   1) 会自己在第一项和其余项之间补一条真分隔线（实测 fType 带 MF_SEPARATOR）；
			//   2) 不认 CommandFlags=0x20，把一个空 MUIVerb 的键当成普通项，
			//      直接把键名（"01-sep"）当标题画出来 —— 用户看到的就是一串乱码般的键名。
			// 所以子命令列表里只放真项目，分隔线交给系统自己画。
			int index = 2;
			if (devices != null)
			{
				foreach (DeviceInfo d in devices)
				{
					string keyName = index++.ToString("00") + "-dev";
					using RegistryKey? item = shell.CreateSubKey(keyName);
					if (item == null)
					{
						continue;
					}
					// 级联子项的标题读 MUIVerb，不是键的默认值。
					item.SetValue("MUIVerb", "发给 " + d.Name + "（" + d.KindText + "）", RegistryValueKind.String);
					item.SetValue("MultiSelectModel", "Player", RegistryValueKind.String);
					using RegistryKey? cmd = item.CreateSubKey("command");
					if (cmd != null)
					{
						// --to 带地址，App 收到就直接发，不用再问。
						cmd.SetValue("", "\"" + exe + "\" " + Ipc.TargetArgument + " \"" + d.Address + "\" \"%1\"", RegistryValueKind.String);
						cmd.DeleteValue("DelegateExecute", throwOnMissingValue: false);
					}
				}
			}
		}
	}

	private static IEnumerable<string> DeviceKeyNames()
	{
		for (int i = 0; i < 16; i++)
		{
			yield return "HuaweiShare.D" + i.ToString("00");
		}
	}

	public static void Uninstall()
	{
		foreach (string text in Targets)
		{
			try
			{
				Registry.CurrentUser.DeleteSubKeyTree("Software\\Classes\\" + text + "\\shell\\HuaweiShare.Send", throwOnMissingSubKey: false);
			}
			catch
			{
			}
			// 老版本留下的键（根上直接挂 command / 平铺的设备项）一并清掉。
			TryDeleteSubKeyTree("Software\\Classes\\" + text + "\\shell\\HuaweiShare");
			foreach (string name in DeviceKeyNames())
			{
				TryDeleteSubKeyTree("Software\\Classes\\" + text + "\\shell\\" + name);
			}
		}
		TryDeleteSubKeyTree("Software\\Classes\\" + CascadeKey);
		_deviceSignature = null;
	}

	private static void TryDeleteSubKeyTree(string path)
	{
		try
		{
			Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
		}
		catch
		{
		}
	}

	private static string? FindMenuIcon()
	{
		string folder = AppContext.BaseDirectory;
		DirectoryInfo? directoryInfo = new DirectoryInfo(folder);
		for (int i = 0; i < 6; i++)
		{
			if (directoryInfo == null)
			{
				break;
			}
			string text = Path.Combine(directoryInfo.FullName, "Assets", "Menu-App.ico");
			if (File.Exists(text))
			{
				return text;
			}
			string text2 = Path.Combine(directoryInfo.FullName, "Assets", "HuaweiShare.ico");
			if (File.Exists(text2))
			{
				return text2;
			}
			directoryInfo = directoryInfo.Parent;
		}
		return null;
	}

	private static string? FindExe()
	{
		DirectoryInfo? directoryInfo = new DirectoryInfo(AppContext.BaseDirectory);
		for (int i = 0; i < 6; i++)
		{
			if (directoryInfo == null)
			{
				break;
			}
			string text = Path.Combine(directoryInfo.FullName, "HuaweiShare.exe");
			if (File.Exists(text))
			{
				return text;
			}
			directoryInfo = directoryInfo.Parent;
		}
		string? text2 = Environment.ProcessPath;
		if (!string.IsNullOrEmpty(text2) && text2.EndsWith("HuaweiShare.exe", StringComparison.OrdinalIgnoreCase) && File.Exists(text2))
		{
			return text2;
		}
		return null;
	}
}
