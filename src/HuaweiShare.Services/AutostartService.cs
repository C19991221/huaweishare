using System;
using System.IO;
using Microsoft.Win32;

namespace HuaweiShare.Services;

public static class AutostartService
{
	private const string RunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string ValueName = "HuaweiShare";

	/// <summary>开机自启用的命令行开关：只进托盘，不弹主窗口。</summary>
	public const string SilentArgument = "--tray";

	/// <summary>原版安装包带的启动脚本名。留着只为兼容老版本装出来的目录。</summary>
	private const string LegacyScript = "启动HuaweiShare.vbs";

	public static bool IsEnabled
	{
		get
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			return registryKey?.GetValue("HuaweiShare") != null;
		}
	}

	public static void SetEnabled(bool on)
	{
		string exe = Path.Combine(AppContext.BaseDirectory, "HuaweiShare.exe");
		using RegistryKey? registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		if (registryKey == null)
		{
			throw new InvalidOperationException("无法打开注册表 Run 项");
		}
		if (on)
		{
			// 直接写 exe + --tray，不走启动脚本。原因有两个：
			//   1. 原版带的 启动HuaweiShare.vbs 里写死了「出厂那台机器」的绝对路径，
			//      换台电脑装上就指向不存在的文件，开机自启会静默失效；
			//   2. wscript 不能把参数透传给被启动的程序，注册表里的 --tray 传不进去，
			//      于是开机还是会把主窗口弹出来。
			// HuaweiShare.exe 是 GUI 子系统（PE subsystem=2），自己就没有控制台，
			// 不需要靠 vbs 的隐藏窗口参数来遮。
			registryKey.SetValue("HuaweiShare", "\"" + exe + "\" " + SilentArgument, RegistryValueKind.String);
			RemoveLegacyScript();
			return;
		}
		try
		{
			registryKey.DeleteValue("HuaweiShare", throwOnMissingValue: false);
		}
		catch
		{
		}
	}

	/// <summary>
	/// 自愈：老版本写进注册表的是「wscript + 启动HuaweiShare.vbs」，而那个 vbs 里
	/// 写死的是出厂机器的路径。用户从老版本升级上来后，自启项会指向一个不存在的
	/// 脚本，开机什么都不发生，用户还以为是自己没开。
	///
	/// 这里在每次启动时对一遍：开着自启、但值不是指向本目录的 exe，就重写成
	/// exe + --tray。已经在正确状态时什么都不做。
	/// </summary>
	public static void RepairIfNeeded()
	{
		try
		{
			using RegistryKey? registryKey = Registry.CurrentUser.OpenSubKey(RunKey, writable: false);
			object? current = registryKey?.GetValue(ValueName);
			if (current == null)
			{
				// 没开自启，不该替用户开。
				return;
			}
			string exe = Path.Combine(AppContext.BaseDirectory, "HuaweiShare.exe");
			string expected = "\"" + exe + "\" " + SilentArgument;
			if (string.Equals(Convert.ToString(current), expected, StringComparison.OrdinalIgnoreCase))
			{
				return;
			}
			SetEnabled(true);
		}
		catch
		{
			// 自启是锦上添花，修不好也不能影响主流程。
		}
	}

	/// <summary>
	/// 删掉老版本留下的启动脚本：它写死路径、又不透传参数，留着只会让人以为自启配好了。
	/// 删不掉就算了，反正注册表已经不指向它。
	/// </summary>
	private static void RemoveLegacyScript()
	{
		try
		{
			string script = Path.Combine(AppContext.BaseDirectory, LegacyScript);
			if (File.Exists(script))
			{
				File.Delete(script);
			}
		}
		catch
		{
		}
	}
}
