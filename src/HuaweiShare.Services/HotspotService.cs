using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Networking.Connectivity;
using Windows.Networking.NetworkOperators;

namespace HuaweiShare.Services;

/// <summary>
/// 没有路由器 / 不在同一局域网时的兜底通道：把本机变成一个 Wi-Fi 热点，
/// 手机连上来之后就和 PC 处在同一个网段，引擎的 UDP 广播会自动把新网卡纳入，
/// 收发流程完全不用改。
///
/// 实测（Realtek RTL8852BE + Win11）：
///  - StartTetheringAsync() 成功后系统会出现 "Microsoft Wi-Fi Direct Virtual Adapter"，
///    IP 固定为 192.168.137.1/24；
///  - 引擎重启后日志里会出现 "网卡: ..., 192.168.137.1"，说明它已在该网段广播；
///  - 热点开启时 Wi-Fi 仍可保持连接路由器（两者共存）。
/// </summary>
public static class HotspotService
{
	public sealed class State
	{
		public bool Supported;

		public bool Running;

		public string Ssid = "";

		public string Passphrase = "";

		public string Message = "";

		public override string ToString()
		{
			return Message;
		}
	}

	private static readonly object Gate = new object();

	private static NetworkOperatorTetheringManager? _manager;

	private static string _ssid = "";

	private static string _pass = "";

	/// <summary>挑一个能用的 ConnectionProfile。没有联网时 GetInternetConnectionProfile() 会是 null。</summary>
	private static ConnectionProfile? PickProfile()
	{
		try
		{
			ConnectionProfile? direct = NetworkInformation.GetInternetConnectionProfile();
			if (direct != null && direct.NetworkAdapter != null)
			{
				return direct;
			}
		}
		catch
		{
		}
		try
		{
			// 优先 Wi-Fi 网卡；其次任意有网卡的配置。热点必须绑在一块物理网卡上。
			List<ConnectionProfile> all = NetworkInformation.GetConnectionProfiles().Where(p => p != null).ToList();
			ConnectionProfile? wlan = all.FirstOrDefault(p => p.IsWlanConnectionProfile && p.NetworkAdapter != null);
			if (wlan != null)
			{
				return wlan;
			}
			return all.FirstOrDefault(p => p.NetworkAdapter != null);
		}
		catch
		{
			return null;
		}
	}

	private static NetworkOperatorTetheringManager? Manager()
	{
		lock (Gate)
		{
			if (_manager != null)
			{
				return _manager;
			}
			try
			{
				ConnectionProfile? profile = PickProfile();
				if (profile == null)
				{
					return null;
				}
				_manager = NetworkOperatorTetheringManager.CreateFromConnectionProfile(profile);
				try
				{
					// 默认 Windows 会在 5 分钟没人连时自动关热点，这里关掉这个超时。
					NetworkOperatorTetheringManager.DisableNoConnectionsTimeout();
				}
				catch
				{
				}
				return _manager;
			}
			catch
			{
				return null;
			}
		}
	}

	public static State Snapshot()
	{
		State state = new State();
		NetworkOperatorTetheringManager? manager = Manager();
		if (manager == null)
		{
			state.Supported = false;
			state.Message = "这台电脑的无线网卡不支持创建热点";
			return state;
		}
		try
		{
			state.Supported = true;
			state.Running = manager.TetheringOperationalState == TetheringOperationalState.On;
			if (string.IsNullOrEmpty(_ssid))
			{
				try
				{
					NetworkOperatorTetheringAccessPointConfiguration config = manager.GetCurrentAccessPointConfiguration();
					state.Ssid = config.Ssid;
					state.Passphrase = config.Passphrase;
				}
				catch
				{
				}
			}
			else
			{
				state.Ssid = _ssid;
				state.Passphrase = _pass;
			}
			state.Message = state.Running ? "热点已开启" : "热点已关闭";
		}
		catch (Exception ex)
		{
			state.Supported = false;
			state.Message = ex.Message;
		}
		return state;
	}

	/// <summary>开启热点。成功返回 null，失败返回原因。</summary>
	public static async Task<string?> StartAsync(string? ssid = null, string? passphrase = null)
	{
		NetworkOperatorTetheringManager? manager = Manager();
		if (manager == null)
		{
			return "没有可用的无线网卡，无法创建热点";
		}
		try
		{
			if (manager.TetheringOperationalState == TetheringOperationalState.On)
			{
				return null;
			}
		}
		catch
		{
		}
		try
		{
			string text = string.IsNullOrWhiteSpace(ssid) ? DefaultSsid() : ssid.Trim();
			string text2 = string.IsNullOrWhiteSpace(passphrase) ? DefaultPassphrase() : passphrase.Trim();
			if (text2.Length < 8 || text2.Length > 63)
			{
				return "热点密码需要 8-63 个字符";
			}
			NetworkOperatorTetheringAccessPointConfiguration config = new NetworkOperatorTetheringAccessPointConfiguration
			{
				Ssid = text,
				Passphrase = text2
			};
			try
			{
				config.Band = TetheringWiFiBand.Auto;
			}
			catch
			{
			}
			await manager.ConfigureAccessPointAsync(config);
			NetworkOperatorTetheringOperationResult result = await manager.StartTetheringAsync();
			if (result.Status != TetheringOperationStatus.Success)
			{
				string text3 = string.IsNullOrWhiteSpace(result.AdditionalErrorMessage) ? result.Status.ToString() : result.AdditionalErrorMessage;
				return "开启热点失败：" + text3;
			}
			_ssid = text;
			_pass = text2;
			return null;
		}
		catch (Exception ex)
		{
			return "开启热点失败：" + ex.Message;
		}
	}

	/// <summary>关闭热点。实测 StopTetheringAsync 偶尔会超时，这里重试两次。</summary>
	public static async Task<string?> StopAsync()
	{
		NetworkOperatorTetheringManager? manager = Manager();
		if (manager == null)
		{
			return "没有可用的无线网卡";
		}
		for (int attempt = 0; attempt < 3; attempt++)
		{
			try
			{
				if (manager.TetheringOperationalState != TetheringOperationalState.On)
				{
					return null;
				}
			}
			catch
			{
			}
			try
			{
				NetworkOperatorTetheringOperationResult result = await manager.StopTetheringAsync();
				if (result.Status == TetheringOperationStatus.Success)
				{
					return null;
				}
				if (attempt == 2)
				{
					return "关闭热点失败：" + result.Status;
				}
			}
			catch
			{
				if (attempt == 2)
				{
					return "关闭热点失败（可能已经关了）";
				}
			}
			await Task.Delay(1200).ConfigureAwait(continueOnCapturedContext: false);
		}
		return null;
	}

	private static string DefaultSsid()
	{
		string text = AppSettings.Current.EffectiveDeviceName;
		if (text.Length > 20)
		{
			text = text.Substring(0, 20);
		}
		return text + "-Share";
	}

	private static string DefaultPassphrase()
	{
		// 固定 12 位可读密码，避免每次都不一样、用户还得重新输。
		string text = "hshare";
		string text2 = Environment.MachineName.Replace("-", "");
		if (text2.Length > 6)
		{
			text2 = text2.Substring(text2.Length - 6);
		}
		return text + text2;
	}

	/// <summary>随机密码：去掉容易看错的 0/O/1/l/I。</summary>
	public static string RandomPassphrase()
	{
		const string alnum = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
		System.Random random = new System.Random();
		char[] buffer = new char[12];
		for (int i = 0; i < buffer.Length; i++)
		{
			buffer[i] = alnum[random.Next(alnum.Length)];
		}
		return new string(buffer);
	}

	/// <summary>本机热点网段的 IPv4（通常是 192.168.137.1），没开热点时返回 null。</summary>
	public static string? HotspotAddress()
	{
		foreach (string address in LocalAddresses())
		{
			if (address.StartsWith("192.168.137.", StringComparison.Ordinal))
			{
				return address;
			}
		}
		return null;
	}

	public static List<string> LocalAddresses()
	{
		List<string> list = new List<string>();
		try
		{
			foreach (Windows.Networking.HostName host in Windows.Networking.Connectivity.NetworkInformation.GetHostNames())
			{
				if (host.Type == Windows.Networking.HostNameType.Ipv4 && !string.IsNullOrEmpty(host.DisplayName))
				{
					list.Add(host.DisplayName);
				}
			}
		}
		catch
		{
		}
		return list;
	}

	/// <summary>当前是否有可用的局域网地址（排除 169.254 自动私有地址和虚拟网卡）。</summary>
	public static bool HasUsableLan()
	{
		foreach (string address in LocalAddresses())
		{
			if (address.StartsWith("169.254.", StringComparison.Ordinal) || address == "127.0.0.1")
			{
				continue;
			}
			if (address.StartsWith("172.18.", StringComparison.Ordinal))
			{
				// Hyper-V 默认交换机，不通手机
				continue;
			}
			return true;
		}
		return false;
	}
}

