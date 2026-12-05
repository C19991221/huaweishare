using System;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;

namespace HuaweiShare.Services;

/// <summary>
/// 读 / 改当前网络的「公用 or 专用」位置。
///
/// 为什么要单独做：Windows 在「公用网络」下默认拒绝入站连接，
/// 即使 firewall 规则放行了也不生效。手机→电脑收不到文件，这是第二常见的原因。
///
/// 实现上不引 System.Management（会拖 WMI，且慢），
/// 直接走 WinRT 的 NetworkInformation + 注册表判断当前 profile。
/// </summary>
public static class NetworkCategory
{
	/// <summary>当前网络是不是「公用」。读不出来返回 null。</summary>
	public static bool? IsPublic()
	{
		try
		{
			// NetworkInformation.GetInternetConnectionProfile() 在 .NET 桌面应用里
			// 可以直接用 Windows.Networking.Connectivity 的投影。
			Windows.Networking.Connectivity.ConnectionProfile? profile =
				Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile();
			if (profile == null)
			{
				return null;
			}
			Windows.Networking.Connectivity.NetworkConnectivityLevel level = profile.GetNetworkConnectivityLevel();
			if (level == Windows.Networking.Connectivity.NetworkConnectivityLevel.None)
			{
				return null;
			}
			string name = profile.ProfileName ?? "";
			return RegistryCategory(name);
		}
		catch
		{
			return null;
		}
	}

	/// <summary>
	/// 从注册表读当前无线/有线 profile 的 Category。
	/// Category: 0=公用 1=专用 2=域。这是 Windows 自己存的位置，
	/// 比 NetworkListManager 的 COM 接口轻。
	/// </summary>
	private static bool? RegistryCategory(string profileName)
	{
		if (string.IsNullOrWhiteSpace(profileName))
		{
			return null;
		}
		try
		{
			foreach (string root in new[]
			{
				@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Profiles",
				@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Signatures\Unmanaged",
				@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Signatures\Managed"
			})
			{
				using Microsoft.Win32.RegistryKey? key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(root);
				if (key == null)
				{
					continue;
				}
				foreach (string sub in key.GetSubKeyNames())
				{
					using Microsoft.Win32.RegistryKey? item = key.OpenSubKey(sub);
					if (item == null)
					{
						continue;
					}
					string? desc = item.GetValue("Description") as string;
					string? profile = item.GetValue("ProfileName") as string;
					string match = !string.IsNullOrEmpty(profile) ? profile! : (desc ?? "");
					if (string.IsNullOrEmpty(match))
					{
						continue;
					}
					if (!string.Equals(match, profileName, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					object? cat = item.GetValue("Category");
					if (cat == null)
					{
						continue;
					}
					int value = Convert.ToInt32(cat);
					// 0 = 公用；1 = 专用；2 = 域（域网络等同于专用）
					return value == 0;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	/// <summary>
	/// 把当前网络改成「专用」。成功返回 null，失败返回原因。
	///
	/// powershell 的 Set-NetConnectionProfile 需要管理员，
	/// 所以走 UAC 提权；用户点「否」时如实返回。
	/// </summary>
	public static string? SetCurrentPrivate()
	{
		try
		{
			// 先拿当前 profile 名，只改这一个，不动别的网络。
			string? name = null;
			try
			{
				Windows.Networking.Connectivity.ConnectionProfile? profile =
					Windows.Networking.Connectivity.NetworkInformation.GetInternetConnectionProfile();
				name = profile?.ProfileName;
			}
			catch
			{
			}
			string script = string.IsNullOrWhiteSpace(name)
				? "Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private"
				: ("Set-NetConnectionProfile -Name " + Quote(name!) + " -NetworkCategory Private");
			System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo
			{
				FileName = "powershell.exe",
				Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command " + Quote(script),
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
			};
			using System.Diagnostics.Process? p = System.Diagnostics.Process.Start(info);
			if (p == null)
			{
				return "无法启动提权进程。";
			}
			p.WaitForExit(20000);
			if (p.ExitCode != 0)
			{
				return "系统返回错误码 " + p.ExitCode + "，可能需要手动在「设置 → 网络和 Internet → 属性」里改成专用网络。";
			}
			bool? after = IsPublic();
			if (after == true)
			{
				return "命令执行了但当前网络还是公用，请手动改：设置 → 网络和 Internet → 点当前 Wi-Fi → 网络配置文件 → 专用。";
			}
			return null;
		}
		catch (Exception ex)
		{
			return ex.Message + "（用户取消或权限不足）";
		}
	}

	private static string Quote(string text)
	{
		return "'" + text.Replace("'", "''") + "'";
	}
}
