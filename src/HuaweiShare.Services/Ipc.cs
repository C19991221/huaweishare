using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace HuaweiShare.Services;

public static class Ipc
{
	public const string PipeName = "HuaweiShare.Pipe.v1";

	/// <summary>
	/// 待发送的批次。每一项自带 target —— 绝不能把 target 绑在计时器回调上。
	///
	/// 老实现是 <c>new Timer(Flush, deliver, 220, Infinite)</c>，只有第一次
	/// 创建计时器时传的那个 <c>deliver</c> 会被永久复用（Timer 的回调委托不会随
	/// <c>Change()</c> 更新）。而 <c>deliver</c> 的闭包里含着 target，于是
	/// **本次运行中第一次右键点的是谁，之后每一次右键都发给谁**——
	/// 用户看到的就是「随机发了一个」或者「没弹窗」。
	/// 多选文件时资源管理器会为每个文件各启一个进程（MultiSelectModel=Player），
	/// 这些请求几乎同时到达，更会把不同 target 的批次混在一起。
	/// </summary>
	private sealed class Batch
	{
		public readonly List<string> Files = new List<string>();

		public string Target = "";

		public bool Pick;
	}

	/// <summary>按 target 归并的待发批次；同一 target 的连续请求合并成一次发送。</summary>
	private static readonly List<Batch> Pending = new List<Batch>();

	private static readonly object PendingGate = new object();

	private static Timer? _flushTimer;

	private static Action<string[], string>? _deliver;

	/// <summary>
	/// 命令行里的占位符（<c>%1</c> 之类）在极少数情况下会原样传进来，
	/// 比如菜单是旧版本写的、或者 shell 没做替换。这些不是文件，直接丢。
	/// </summary>
	/// <summary>
	/// 命令行里「看起来是要发文件」的原始参数，不做存在性校验。
	///
	/// 用途：区分「右键某个文件启动」和「用户直接双击图标启动」。
	/// <see cref="NormalizeFiles"/> 会因为文件不存在 / 权限 / 网络盘掉线而返回空，
	/// 但那时**绝不能**把主窗口弹出来当回应——用户点的是「发送」，
	/// 结果窗口跳出来什么都没有，观感就是「右键有时会打开主页面」。
	/// </summary>
	public static string[] FileArguments(IEnumerable<string> raw)
	{
		List<string> list = new List<string>();
		bool expectTarget = false;
		foreach (string item in raw)
		{
			if (item == null)
			{
				continue;
			}
			string text = item.Trim();
			if (text.Length >= 2 && text.StartsWith('"') && text.EndsWith('"'))
			{
				text = text.Substring(1, text.Length - 2).Trim();
			}
			if (expectTarget)
			{
				// 上面是 --to，这一段是地址，不是文件。
				expectTarget = false;
				continue;
			}
			if (text.Equals("--to", StringComparison.OrdinalIgnoreCase) || text.Equals("/to", StringComparison.OrdinalIgnoreCase))
			{
				expectTarget = true;
				continue;
			}
			if (text.StartsWith("--", StringComparison.Ordinal) || (text.StartsWith("/", StringComparison.Ordinal) && text.Length <= 12))
			{
				continue;
			}
			if (IsShellPlaceholder(text))
			{
				continue;
			}
			list.Add(text);
		}
		return list.ToArray();
	}

	private static bool IsShellPlaceholder(string text)
	{
		return text == "%1" || text == "%*" || text == "%V" || text == "%L" || text == "*";
	}

	public static string[] NormalizeFiles(IEnumerable<string> raw)
	{
		List<string> list = new List<string>();
		foreach (string item in raw)
		{
			if (string.IsNullOrWhiteSpace(item))
			{
				continue;
			}
			string text = item.Trim();
			if (text.Length >= 2 && text.StartsWith('"') && text.EndsWith('"'))
			{
				text = text.Substring(1, text.Length - 2);
			}
			if (text.Length >= 2 && text.StartsWith('"') && text.EndsWith('"'))
			{
				text = text.Substring(1, text.Length - 2);
			}
			text = text.Trim();
			if (IsShellPlaceholder(text))
			{
				continue;
			}
			// 只跳过我们自己定义的开关键（--to / --pick / --tray …）。
			// 老实现写的是「以 -- 开头就跳过」，而且**顺带把所有 .exe 文件也跳过了**：
			// 右键一个 exe 时这里返回空，上层就以为「没有文件」，
			// 转而去叫主窗口——这正是「部分文件右键会打开主页面」的原因之一。
			if (text.StartsWith("--", StringComparison.Ordinal) || text.StartsWith("/", StringComparison.Ordinal) && text.Length <= 12)
			{
				continue;
			}
			try
			{
				// 先按「存在的路径」收；文件不存在时也保留，
				// 由上层决定要不要报错——总比静默把主窗口弹出来好。
				if (Directory_Exists(text) || File_Exists(text))
				{
					string fullPath = System.IO.Path.GetFullPath(text);
					if (!list.Contains(fullPath))
					{
						list.Add(fullPath);
					}
				}
				else if (System.IO.Path.IsPathRooted(text) && (text.Contains('\\') || text.Contains('/')))
				{
					// 路径看着像真路径但暂时取不到（网络盘掉线、刚被删、权限不够）。
					// 仍旧交给上层，让用户看到「发送失败：文件不存在」而不是莫名其妙弹主窗口。
					string fullPath = System.IO.Path.GetFullPath(text);
					if (!list.Contains(fullPath))
					{
						list.Add(fullPath);
					}
				}
			}
			catch
			{
			}
		}
		return list.ToArray();
	}

	private static bool File_Exists(string path)
	{
		try
		{
			return System.IO.File.Exists(path);
		}
		catch
		{
			return false;
		}
	}

	private static bool Directory_Exists(string path)
	{
		try
		{
			return System.IO.Directory.Exists(path);
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// 攒一小会儿再一起发，避免「多选 20 个文件 → 资源管理器启动 20 个进程」
	/// 变成 20 次独立推送。
	///
	/// 关键点：回调（含 target）在 <see cref="_deliver"/> 上，每次 <see cref="Enqueue"/>
	/// 都会覆盖它；批次各自记住自己的 target，不依赖回调闭包。
	/// </summary>
	public static void Enqueue(Action<string[], string> deliver, string[] files, string target = "", bool pick = false)
	{
		if (files == null || files.Length == 0)
		{
			return;
		}
		lock (PendingGate)
		{
			_deliver = deliver;
			// 同一个 target 的请求并进同一批；不同 target 分开，免得发错人。
			Batch? batch = null;
			foreach (Batch b in Pending)
			{
				if (b.Target == target && b.Pick == pick)
				{
					batch = b;
					break;
				}
			}
			if (batch == null)
			{
				batch = new Batch
				{
					Target = target,
					Pick = pick
				};
				Pending.Add(batch);
			}
			foreach (string file in files)
			{
				if (!batch.Files.Contains(file))
				{
					batch.Files.Add(file);
				}
			}
			if (_flushTimer == null)
			{
				// 回调只做「把当前 Pending 全部取走」，不再依赖闭包。
				_flushTimer = new Timer(Flush, null, 220, Timeout.Infinite);
			}
			else
			{
				_flushTimer.Change(220, Timeout.Infinite);
			}
		}
	}

	/// <summary>
	/// 「强制让用户选设备」的标记。右键菜单里那条
	/// 「用华为分享发送（选择设备）」就带 <c>--pick</c>，
	/// 即使已经绑定了设备也要弹选择框——菜单上写着「选择设备」，
	/// 点了却直接发出去会让人以为没生效。
	/// </summary>
	public const string PickMarker = "--pick";

	/// <summary>右键菜单里点了具体设备时带上的开关，后面紧跟 <c>地址:端口</c>。</summary>
	public const string TargetArgument = "--to";

	/// <summary>
	/// 从命令行里摘出 <c>--to 地址:端口</c>。右键菜单点了具体设备时会带这个，
	/// 意思是「别问，直接发给它」。找到 <c>--pick</c> 则返回 <see cref="PickMarker"/>。
	/// 都没有就返回空串。
	/// </summary>
	public static string ExtractTarget(IEnumerable<string> raw)
	{
		bool expect = false;
		foreach (string item in raw)
		{
			if (item == null)
			{
				continue;
			}
			string text = item.Trim().Trim('"');
			if (expect)
			{
				return text;
			}
			if (text.Equals(TargetArgument, StringComparison.OrdinalIgnoreCase) || text.Equals("/to", StringComparison.OrdinalIgnoreCase))
			{
				expect = true;
				continue;
			}
			if (text.Equals(PickMarker, StringComparison.OrdinalIgnoreCase) || text.Equals("/pick", StringComparison.OrdinalIgnoreCase))
			{
				return PickMarker;
			}
		}
		return "";
	}

	/// <summary>
	/// 把「地址:端口」拆开。端口缺省用 5684；格式不对返回 false。
	/// </summary>
	public static bool SplitTarget(string address, out string ip, out int port)
	{
		ip = "";
		port = DefaultPort;
		if (string.IsNullOrWhiteSpace(address))
		{
			return false;
		}
		string text = address.Trim();
		int num = text.LastIndexOf(':');
		if (num > 0 && num < text.Length - 1)
		{
			if (int.TryParse(text.Substring(num + 1), out int result) && result > 0 && result <= 65535)
			{
				ip = text.Substring(0, num).Trim();
				port = result;
				return ip.Length > 0;
			}
		}
		ip = text;
		return ip.Length > 0 && !ip.Contains(':');
	}

	public const int DefaultPort = 5684;

	private static void Flush(object? state)
	{
		List<Batch> batches;
		Action<string[], string>? deliver;
		lock (PendingGate)
		{
			if (Pending.Count == 0)
			{
				return;
			}
			// 注意：Timer 的回调 state 永远是第一次创建时传进去的那个，
			// 所以这里刻意不读 state，全部取静态字段里的最新值。
			batches = new List<Batch>(Pending);
			Pending.Clear();
			deliver = _deliver;
		}
		if (deliver == null)
		{
			return;
		}
		foreach (Batch batch in batches)
		{
			string target = batch.Target;
			string[] files = batch.Files.ToArray();
			Action<string[], string> callback = deliver;
			try
			{
				Task.Run(delegate
				{
					try
					{
						callback(files, target);
					}
					catch
					{
					}
				});
			}
			catch
			{
			}
		}
	}
}
