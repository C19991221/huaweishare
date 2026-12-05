using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace HuaweiShare.Services;

public static class ReceiverService
{
	private static readonly object Gate = new object();

	public static bool IsRunning { get; private set; }

	public static string? CurrentName { get; private set; }

	public static string CurrentDest { get; private set; } = "";

	public const ushort DefaultPort = 5684;

	public static void Start(string? dest = null, string? name = null, ushort port = DefaultPort)
	{
		lock (Gate)
		{
			if (IsRunning)
			{
				return;
			}
			string text = ResolveDest(dest);
			uint waitMs = 0u;
			int lastCode = 0;
			string lastError = "";
			for (int i = 0; i < 16; i++)
			{
				if (TryStartOnce(text, name, port, out lastCode, out lastError))
				{
					IsRunning = true;
					CurrentName = name;
					CurrentDest = text;
					if (i > 0)
					{
						Log($"接收服务在重试 {i} 次后启动成功（等待 {waitMs}ms）");
					}
					return;
				}
				if (lastCode != -2)
				{
					throw new InvalidOperationException(string.IsNullOrEmpty(lastError) ? $"启动接收服务失败（代码 {lastCode}）" : lastError);
				}
				Thread.Sleep(120);
				waitMs += 120;
			}
			throw new InvalidOperationException($"端口 {port} 仍被占用：{lastError}");
		}
	}

	public static string ResolveDest(string? dest)
	{
		string text = (string.IsNullOrWhiteSpace(dest) ? AppSettings.Current.EffectiveReceiveDir : dest.Trim());
		try
		{
			Directory.CreateDirectory(text);
		}
		catch
		{
		}
		return text;
	}

	public static void Stop()
	{
		lock (Gate)
		{
			try
			{
				EngineApi.hse_stop_service();
			}
			catch
			{
			}
			IsRunning = false;
		}
	}

	public static async Task RestartAsync(string? dest = null, string? name = null, ushort port = DefaultPort)
	{
		Stop();
		await Task.Delay(400).ConfigureAwait(continueOnCapturedContext: false);
		await Task.Run(delegate
		{
			Start(dest, name, port);
		}).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static bool TryStartOnce(string? dest, string? name, ushort port, out int code, out string error)
	{
		// 实测结论（hsharengine 1.8.6）：hse_start_service 的 dest 参数会被引擎忽略，
		// 只有 hse_set_dest 写入的 config.json 才生效；若 config 里 dest 为空，
		// 引擎会退回「进程当前工作目录」，导致文件落到程序目录而不是收件目录。
		string text = ResolveDest(dest);
		nint num = EngineApi.ToUtf8(text);
		try
		{
			EngineApi.hse_set_dest(num);
		}
		catch
		{
		}
		finally
		{
			EngineApi.Free(num);
		}
		nint num2 = EngineApi.ToUtf8(name ?? "");
		int autoAccept = (AppSettings.Current.AutoAccept ? 1 : 0);
		try
		{
			// 实测：hse_set_dest 重写 config.json 时会把 auto_accept 一起抹掉，
			// 所以每次启动都要重新下发一次，不能只依赖 config。
			try
			{
				EngineApi.hse_set_auto_accept(autoAccept);
			}
			catch
			{
			}
			code = EngineApi.hse_start_service(IntPtr.Zero, num2, port, autoAccept);
			if (code == 0)
			{
				error = "";
				return true;
			}
			error = EngineApi.LastError();
			return false;
		}
		finally
		{
			EngineApi.Free(num2);
		}
	}

	private static void Log(string text)
	{
		try
		{
			Debug.WriteLine("[ReceiverService] " + text);
		}
		catch
		{
		}
	}
}
