using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HuaweiShare.Services;

public sealed class IpcServer : IDisposable
{
	private readonly Action<string[], string> _onFiles;

	private readonly Action<string>? _onCommand;

	private CancellationTokenSource? _cts;

	private Task? _loop;

	/// <param name="onFiles">收到文件时回调：文件列表 + 指定的设备地址（空串=让用户选）。</param>
	public IpcServer(Action<string[], string> onFiles, Action<string>? onCommand = null)
	{
		_onFiles = onFiles;
		_onCommand = onCommand;
	}

	public void Start()
	{
		_cts = new CancellationTokenSource();
		_loop = Task.Run(() => LoopAsync(_cts.Token));
	}

	public void Stop()
	{
		try
		{
			_cts?.Cancel();
		}
		catch
		{
		}
	}

	private async Task LoopAsync(CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				using NamedPipeServerStream server = new NamedPipeServerStream("HuaweiShare.Pipe.v1", PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
				await server.WaitForConnectionAsync(token).ConfigureAwait(continueOnCapturedContext: false);
				using StreamReader reader = new StreamReader(server, Encoding.UTF8);
				List<string> lines = new List<string>();
				string text;
				while ((text = await reader.ReadLineAsync().ConfigureAwait(continueOnCapturedContext: false)) != null)
				{
					if (!string.IsNullOrWhiteSpace(text))
					{
						lines.Add(text.Trim());
					}
				}
				if (lines.Count == 0)
				{
					continue;
				}
				if (lines[0].StartsWith("cmd:", StringComparison.Ordinal))
				{
					_onCommand?.Invoke(lines[0].Substring(4).Trim());
					continue;
				}
				// 客户端可能把「发给谁」放在第一行（右键菜单点的是具体设备）。
				string target = "";
				if (lines[0].StartsWith("to:", StringComparison.Ordinal))
				{
					target = lines[0].Substring(3).Trim();
					lines.RemoveAt(0);
				}
				// 「强制弹选择框」也走第一行，理由同上：不能和文件路径混淆。
				bool pick = false;
				if (lines.Count > 0 && lines[0].StartsWith("pick:", StringComparison.Ordinal))
				{
					pick = true;
					lines.RemoveAt(0);
				}
				string[] array = Ipc.NormalizeFiles(lines);
				if (array.Length != 0)
				{
					// target 和 pick 必须跟着这一批走，不能靠 Enqueue 的闭包——
					// 闭包会被下一次请求覆盖，导致「右键点 A 却发给了 B」。
					// pick 转成 PickMarker 往下传，否则下游会当成「没指定设备」，
					// 于是回落到绑定设备、该弹的框也弹不出来。
					Ipc.Enqueue(delegate(string[] files, string t)
					{
						_onFiles(files, t);
					}, array, pick ? Ipc.PickMarker : target, pick);
				}
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch
			{
				try
				{
					await Task.Delay(300, token).ConfigureAwait(continueOnCapturedContext: false);
				}
				catch
				{
					break;
				}
			}
		}
	}

	public void Dispose()
	{
		Stop();
		_cts?.Dispose();
	}
}
