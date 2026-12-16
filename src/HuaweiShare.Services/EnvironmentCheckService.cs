using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Text;

namespace HuaweiShare.Services;

/// <summary>一项环境检查的结果。</summary>
public sealed class CheckItem
{
	public string Name { get; init; } = "";

	public bool Ok { get; set; }

	public string Detail { get; set; } = "";

	/// <summary>能不能自动修。修不好的会告诉用户该怎么做。</summary>
	public bool Fixable { get; init; }

	/// <summary>执行修复；返回 null 表示修好了，否则返回失败原因。</summary>
	public Func<string?>? Fix { get; init; }
}

/// <summary>
/// 「检查环境」用的自检 + 自动修复。
///
/// 设计原则：每一项检查都要能在**没有管理员权限**的情况下跑通；
/// 只有真正需要提权的修复（加防火墙规则、切网络位置）才单独弹 UAC。
///
/// 覆盖的实际故障（都是「手机→电脑收不到」的真实原因）：
/// 1. Windows 防火墙挡掉入站 5684 端口（最常见，第一次运行时没点「允许访问」）
/// 2. 当前网络位置是「公用」，即使加了规则系统也不放行入站
/// 3. 端口 5684 被别的程序占用，引擎压根没起来
/// 4. 收件目录被删/不可写，落盘失败
/// 5. 引擎 DLL 缺失或加载失败
/// 6. 本机没有局域网 IPv4（没连 Wi-Fi / 只有虚拟网卡）
/// </summary>
public static class EnvironmentCheckService
{
	public const ushort Port = 5684;

	private const string RuleName = "HuaweiShare 文件接收";

	// UDP 发现走单独一条入站规则（旧版只有 TCP）；名字加后缀区分，删除时两条分别按名清。
	private const string RuleNameUdp = RuleName + " UDP";

	/// <summary>跑一遍全部检查。顺序按「最可能出问题」排。</summary>
	public static List<CheckItem> Run()
	{
		List<CheckItem> list = new List<CheckItem>();
		list.Add(CheckEngine());
		list.Add(CheckLocalAddress());
		list.Add(CheckFirewall());
		list.Add(CheckNetworkCategory());
		list.Add(CheckPort());
		list.Add(CheckService());
		list.Add(CheckReceiveDir());
		return list;
	}

	// ── 1. 引擎 ──────────────────────────────────────────────

	private static CheckItem CheckEngine()
	{
		string dll = Path.Combine(AppContext.BaseDirectory, "hsharengine.dll");
		if (!File.Exists(dll))
		{
			return new CheckItem
			{
				Name = "接收引擎",
				Ok = false,
				Detail = "找不到 hsharengine.dll，安装可能不完整，建议重新安装。"
			};
		}
		try
		{
			// hse_version 返回的是引擎里的静态字符串常量，不能走 ReadString（会 hse_free_string）。
			// 一释放就 AccessViolation 把整个进程带走，用 EngineApi.Version() 只读不还。
			string version = EngineApi.Version();
			if (string.IsNullOrEmpty(version))
			{
				return new CheckItem
				{
					Name = "接收引擎",
					Ok = false,
					Detail = "hsharengine.dll 存在但调用失败：" + (EngineApi.LastError() ?? "未知错误")
				};
			}
			return new CheckItem
			{
				Name = "接收引擎",
				Ok = true,
				Detail = "已加载，版本 " + version
			};
		}
		catch (Exception ex)
		{
			return new CheckItem
			{
				Name = "接收引擎",
				Ok = false,
				Detail = "加载失败：" + ex.Message
			};
		}
	}

	// ── 2. 本机局域网地址 ────────────────────────────────────

	private static CheckItem CheckLocalAddress()
	{
		string? address = null;
		try
		{
			address = EngineApi.ReadString(EngineApi.hse_local_address());
		}
		catch
		{
		}
		List<string> lans = EnumLanAddresses();
		if (lans.Count == 0)
		{
			return new CheckItem
			{
				Name = "局域网地址",
				Ok = false,
				Detail = "没找到局域网 IPv4 地址。请先连上 Wi-Fi 或网线，手机和电脑要在同一个网络里。"
			};
		}
		if (string.IsNullOrEmpty(address) || address == "0.0.0.0")
		{
			return new CheckItem
			{
				Name = "局域网地址",
				Ok = false,
				Detail = "引擎还没拿到本机地址（" + string.Join(" / ", lans) + "）。重启接收服务通常能恢复。",
				Fixable = true,
				Fix = delegate
				{
					try
					{
						ReceiverService.Stop();
						ReceiverService.Start(AppSettings.Current.EffectiveReceiveDir, AppSettings.Current.EffectiveDeviceName, Port);
						return null;
					}
					catch (Exception ex)
					{
						return ex.Message;
					}
				}
			};
		}
		return new CheckItem
		{
			Name = "局域网地址",
			Ok = true,
			Detail = address + (lans.Count > 1 ? "（有多块网卡，手机要连对网络）" : "")
		};
	}

	private static List<string> EnumLanAddresses()
	{
		List<string> list = new List<string>();
		try
		{
			foreach (NetworkInterface nif in NetworkInterface.GetAllNetworkInterfaces())
			{
				if (nif.OperationalStatus != OperationalStatus.Up)
				{
					continue;
				}
				if (nif.NetworkInterfaceType == NetworkInterfaceType.Loopback)
				{
					continue;
				}
				foreach (UnicastIPAddressInformation info in nif.GetIPProperties().UnicastAddresses)
				{
					if (info.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(info.Address))
					{
						continue;
					}
					byte[] bytes = info.Address.GetAddressBytes();
					// 169.254.x.x 是没拿到 DHCP 的自分配地址，传不了文件。
					if (bytes[0] == 169 && bytes[1] == 254)
					{
						continue;
					}
					list.Add(info.Address.ToString());
				}
			}
		}
		catch
		{
		}
		return list;
	}

	// ── 3. 防火墙入站规则 ────────────────────────────────────

	private static CheckItem CheckFirewall()
	{
		FirewallState state = FirewallState.Query();
		if (!state.Available)
		{
			return new CheckItem
			{
				Name = "Windows 防火墙",
				Ok = true,
				Detail = "无法读取防火墙状态（" + state.Error + "），已跳过。若手机连不上，请手动允许 HuaweiShare。"
			};
		}
		if (!state.FirewallOn)
		{
			return new CheckItem
			{
				Name = "Windows 防火墙",
				Ok = true,
				Detail = "防火墙已关闭，不会挡入站连接。"
			};
		}
		if (state.HasAllowRule)
		{
			return new CheckItem
			{
				Name = "Windows 防火墙",
				Ok = true,
				Detail = "已有放行规则（" + state.ActiveProfileText + "）。"
			};
		}
		return new CheckItem
		{
			Name = "Windows 防火墙",
			Ok = false,
			Detail = "防火墙开着，但没有放行 HuaweiShare 的入站规则 —— 手机发来的连接会被直接丢掉。"
				+ "这是「手机→电脑一直失败」最常见的原因。",
			Fixable = true,
			Fix = delegate
			{
				return AddFirewallRule();
			}
		};
	}

	/// <summary>用 COM 读防火墙状态：不需要管理员，也不受系统语言影响。</summary>
	private sealed class FirewallState
	{
		public bool Available;
		public string Error = "";
		public bool FirewallOn;
		public bool HasAllowRule;
		public string ActiveProfileText = "";

		public static FirewallState Query()
		{
			FirewallState s = new FirewallState();
			try
			{
				Type? type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
				if (type == null)
				{
					s.Error = "HNetCfg.FwPolicy2 不可用";
					return s;
				}
				object? policy = Activator.CreateInstance(type);
				if (policy == null)
				{
					s.Error = "创建防火墙策略对象失败";
					return s;
				}
				try
				{
					// CurrentProfileTypes 是位掩码：1=域 2=专用 4=公用
					int profiles = Convert.ToInt32(type.InvokeMember("CurrentProfileTypes", BindingFlags.GetProperty, null, policy, null));
					s.ActiveProfileText = ProfileText(profiles);
					bool on = false;
					if ((profiles & 1) != 0)
					{
						on |= CallBool(policy, "FirewallEnabled", 1);
					}
					if ((profiles & 2) != 0)
					{
						on |= CallBool(policy, "FirewallEnabled", 2);
					}
					if ((profiles & 4) != 0)
					{
						on |= CallBool(policy, "FirewallEnabled", 4);
					}
					s.FirewallOn = on;
					s.HasAllowRule = FindAllowRule(type, policy);
					s.Available = true;
				}
				finally
				{
					Release(policy);
				}
			}
			catch (Exception ex)
			{
				s.Error = ex.Message;
			}
			return s;
		}

		private static string ProfileText(int profiles)
		{
			List<string> parts = new List<string>();
			if ((profiles & 1) != 0)
			{
				parts.Add("域网络");
			}
			if ((profiles & 2) != 0)
			{
				parts.Add("专用网络");
			}
			if ((profiles & 4) != 0)
			{
				parts.Add("公用网络");
			}
			return parts.Count == 0 ? "未知" : string.Join(" + ", parts);
		}

		private static bool CallBool(object policy, string name, object arg)
		{
			try
			{
				object? r = policy.GetType().InvokeMember(name, BindingFlags.GetProperty, null, policy, new object[] { arg });
				return r != null && Convert.ToBoolean(r);
			}
			catch
			{
				return false;
			}
		}

		/// <summary>扫描启用的入站放行规则，分别确认 TCP/UDP 5684 是否都对本程序放行；旧版只加 TCP，缺任一协议即返回 false，避免一条 TCP 规则把 UDP 缺口掩盖成已放行。</summary>
		private static bool FindAllowRule(Type type, object policy)
		{
			bool sawTcp = false;
			bool sawUdp = false;
			string exe;
			try
			{
				exe = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "HuaweiShare.exe"));
			}
			catch
			{
				return false;
			}
			try
			{
				object? rules = type.InvokeMember("Rules", BindingFlags.GetProperty, null, policy, null);
				if (rules == null)
				{
					return false;
				}
				if (!(rules is IEnumerable en))
				{
					return false;
				}
				foreach (object? rule in en)
				{
					if (rule == null)
					{
						continue;
					}
					try
					{
						Type rt = rule.GetType();
						string? app = GetString(rt, rule, "ApplicationName");
						if (string.IsNullOrEmpty(app))
						{
							continue;
						}
						if (!string.Equals(app!.Trim('"'), exe, StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
						// Direction: 1=入站 2=出站
						if (GetInt(rt, rule, "Direction") != 1)
						{
							continue;
						}
						// Action: 1=放行 0=阻止
						if (GetInt(rt, rule, "Action") != 1)
						{
							continue;
						}
						if (!GetBool(rt, rule, "Enabled"))
						{
							continue;
						}
						int proto = GetInt(rt, rule, "Protocol");
						string? ports = GetString(rt, rule, "LocalPorts");
						bool allPorts = string.IsNullOrWhiteSpace(ports) || ports!.Trim() == "*";
						bool portCovers = allPorts || ports == Port.ToString();
						// 6=TCP 17=UDP 256=ANY(全协议程序规则)
						if (proto == 256)
						{
							sawTcp = true;
							sawUdp = true;
						}
						else if (portCovers && proto == 6)
						{
							sawTcp = true;
						}
						else if (portCovers && proto == 17)
						{
							sawUdp = true;
						}
					}
					catch
					{
					}
					finally
					{
						Release(rule);
					}
				}
			}
			catch
			{
			}
			return sawTcp && sawUdp;
		}

		private static string? GetString(Type t, object o, string name)
		{
			try
			{
				return t.InvokeMember(name, BindingFlags.GetProperty, null, o, null) as string;
			}
			catch
			{
				return null;
			}
		}

		private static int GetInt(Type t, object o, string name)
		{
			try
			{
				object? v = t.InvokeMember(name, BindingFlags.GetProperty, null, o, null);
				return v == null ? -1 : Convert.ToInt32(v);
			}
			catch
			{
				return -1;
			}
		}

		private static bool GetBool(Type t, object o, string name)
		{
			try
			{
				object? v = t.InvokeMember(name, BindingFlags.GetProperty, null, o, null);
				return v != null && Convert.ToBoolean(v);
			}
			catch
			{
				return false;
			}
		}
	}

	private static void Release(object? com)
	{
		try
		{
			if (com != null && System.Runtime.InteropServices.Marshal.IsComObject(com))
			{
				System.Runtime.InteropServices.Marshal.ReleaseComObject(com);
			}
		}
		catch
		{
		}
	}

	/// <summary>加一条入站放行规则。写防火墙必须提权，所以这里起一个 UAC 进程。</summary>
	private static string? AddFirewallRule()
	{
		string exe;
		try
		{
			exe = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "HuaweiShare.exe"));
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
		// 旧版只加 TCP；手机主动发起发现、或电脑开热点/多网卡时，还需要 UDP 5684 入站放行。
		// 一次 UAC 提权跑一条 cmd /c 链：先按名字清掉旧规则（含旧的纯 TCP 规则），再分别加 TCP、UDP。
		// delete 找不到规则会返回错误，但 cmd 的 & 会继续；先删后加也保证重复点击不堆重复规则。
		string delTcp = "advfirewall firewall delete rule name=\"" + RuleName + "\"";
		string delUdp = "advfirewall firewall delete rule name=\"" + RuleNameUdp + "\"";
		string addTcp = "advfirewall firewall add rule name=\"" + RuleName + "\" dir=in action=allow program=\"" + exe + "\" enable=yes profile=any protocol=TCP localport=" + Port;
		string addUdp = "advfirewall firewall add rule name=\"" + RuleNameUdp + "\" dir=in action=allow program=\"" + exe + "\" enable=yes profile=any protocol=UDP localport=" + Port;
		// 首字符是 n(netsh) 不是引号，cmd /c 不会剥引号；& 在引号外，作为命令分隔符顺序执行。
		string chain = "/c netsh " + delTcp + " & netsh " + delUdp + " & netsh " + addTcp + " & netsh " + addUdp;
		if (!RunElevated("cmd.exe", chain, out string output))
		{
			return string.IsNullOrWhiteSpace(output) ? "需要管理员权限才能添加防火墙规则，操作被取消。" : output.Trim();
		}
		// 再查一次确认真的加上了。
		FirewallState after = FirewallState.Query();
		if (after.Available && !after.HasAllowRule)
		{
			return "规则已写入但复核没通过，请手动在「Windows 安全中心 → 防火墙 → 允许应用通过防火墙」里勾选 HuaweiShare。";
		}
		return null;
	}

	/// <summary>以管理员身份跑一个程序，等它结束。用户点「否」时返回 false。</summary>
	private static bool RunElevated(string file, string args, out string output)
	{
		output = "";
		try
		{
			System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo
			{
				FileName = file,
				Arguments = args,
				UseShellExecute = true,
				Verb = "runas",
				WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
			};
			using System.Diagnostics.Process? p = System.Diagnostics.Process.Start(info);
			if (p == null)
			{
				output = "无法启动提权进程";
				return false;
			}
			p.WaitForExit(20000);
			return true;
		}
		catch (Exception ex)
		{
			output = ex.Message;
			return false;
		}
	}

	// ── 4. 网络位置（公用/专用） ─────────────────────────────

	private static CheckItem CheckNetworkCategory()
	{
		bool? isPublic = NetworkCategory.IsPublic();
		if (!isPublic.HasValue)
		{
			// 读不到就算过：这一项只是「疑似原因」，不能因为读不到就报告故障。
			return new CheckItem
			{
				Name = "网络位置",
				Ok = true,
				Detail = "无法判断（不影响使用，仅作参考）。"
			};
		}
		if (!isPublic.Value)
		{
			return new CheckItem
			{
				Name = "网络位置",
				Ok = true,
				Detail = "当前是「专用网络」，允许局域网设备访问。"
			};
		}
		return new CheckItem
		{
			Name = "网络位置",
			Ok = false,
			Detail = "当前 Wi-Fi 是「公用网络」。Windows 在公用网络下会拦掉大部分入站连接，手机连不上多半是这个原因。"
				+ "建议改成「专用网络」，或者用本机的热点模式。",
			Fixable = true,
			Fix = delegate
			{
				string? r = NetworkCategory.SetCurrentPrivate();
				return r;
			}
		};
	}

	// ── 5. 端口占用 ──────────────────────────────────────────

	private static CheckItem CheckPort()
	{
		try
		{
			IPGlobalProperties props = IPGlobalProperties.GetIPGlobalProperties();
			foreach (System.Net.IPEndPoint tcp in props.GetActiveTcpListeners())
			{
				if (tcp.Port != Port)
				{
					continue;
				}
				if (ReceiverService.IsRunning)
				{
					return new CheckItem
					{
						Name = "端口 " + Port,
						Ok = true,
						Detail = "正在监听（" + tcp + "）"
					};
				}
				return new CheckItem
				{
					Name = "端口 " + Port,
					Ok = false,
					Detail = "端口被别的程序占着，本程序无法接收。可以重启接收服务试试；还不行就找出占用它的程序。",
					Fixable = true,
					Fix = delegate
					{
						try
						{
							ReceiverService.Stop();
							System.Threading.Thread.Sleep(300);
							ReceiverService.Start(AppSettings.Current.EffectiveReceiveDir, AppSettings.Current.EffectiveDeviceName, Port);
							return null;
						}
						catch (Exception ex)
						{
							return ex.Message + "（可以运行 netstat -ano | findstr " + Port + " 看是哪个进程占的）";
						}
					}
				};
			}
			return new CheckItem
			{
				Name = "端口 " + Port,
				Ok = false,
				Detail = "没有程序在监听 " + Port + "，手机连不上。",
				Fixable = true,
				Fix = delegate
				{
					try
					{
						ReceiverService.Start(AppSettings.Current.EffectiveReceiveDir, AppSettings.Current.EffectiveDeviceName, Port);
						return null;
					}
					catch (Exception ex)
					{
						return ex.Message;
					}
				}
			};
		}
		catch (Exception ex)
		{
			return new CheckItem
			{
				Name = "端口 " + Port,
				Ok = true,
				Detail = "无法检测（" + ex.Message + "），已跳过。"
			};
		}
	}

	// ── 6. 接收服务 ──────────────────────────────────────────

	private static CheckItem CheckService()
	{
		if (ReceiverService.IsRunning)
		{
			return new CheckItem
			{
				Name = "接收服务",
				Ok = true,
				Detail = "运行中，设备名「" + AppSettings.Current.EffectiveDeviceName + "」"
			};
		}
		return new CheckItem
		{
			Name = "接收服务",
			Ok = false,
			Detail = "接收服务没启动，手机找不到这台电脑。",
			Fixable = true,
			Fix = delegate
			{
				try
				{
					ReceiverService.Start(AppSettings.Current.EffectiveReceiveDir, AppSettings.Current.EffectiveDeviceName, Port);
					return null;
				}
				catch (Exception ex)
				{
					return ex.Message;
				}
			}
		};
	}

	// ── 7. 收件目录 ──────────────────────────────────────────

	private static CheckItem CheckReceiveDir()
	{
		string dir = AppSettings.Current.EffectiveReceiveDir;
		try
		{
			Directory.CreateDirectory(dir);
			string probe = Path.Combine(dir, ".hshare-write-test");
			File.WriteAllText(probe, "ok");
			File.Delete(probe);
			return new CheckItem
			{
				Name = "收件目录",
				Ok = true,
				Detail = dir
			};
		}
		catch (Exception ex)
		{
			return new CheckItem
			{
				Name = "收件目录",
				Ok = false,
				Detail = "写不进去（" + ex.Message + "），收到的文件会保存失败。",
				Fixable = true,
				Fix = delegate
				{
					try
					{
						AppSettings.Current.ReceiveDir = "";
						AppSettings.Current.Save();
						string fallback = AppSettings.Current.EffectiveReceiveDir;
						Directory.CreateDirectory(fallback);
						ReceiveWatcher.Instance.Rewatch();
						ReceiverService.Stop();
						ReceiverService.Start(fallback, AppSettings.Current.EffectiveDeviceName, Port);
						return null;
					}
					catch (Exception ex2)
					{
						return ex2.Message;
					}
				}
			};
		}
	}

	/// <summary>把结果拼成一段给用户看的文字。</summary>
	public static string Describe(List<CheckItem> items)
	{
		StringBuilder sb = new StringBuilder();
		int bad = 0;
		foreach (CheckItem item in items)
		{
			if (!item.Ok)
			{
				bad++;
			}
		}
		sb.Append(bad == 0 ? "全部正常，手机应该能正常连上。" : ("发现 " + bad + " 个问题：")).Append("\n\n");
		foreach (CheckItem item in items)
		{
			sb.Append(item.Ok ? "✓ " : "✗ ").Append(item.Name).Append('\n');
			sb.Append("    ").Append(item.Detail).Append('\n');
		}
		return sb.ToString().TrimEnd('\n');
	}
}
