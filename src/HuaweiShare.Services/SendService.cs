using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HuaweiShare.Services;

public static class SendService
{
	public static async Task<SendResult> SendAsync(DeviceInfo target, IReadOnlyList<string> files, IProgress<SendProgress>? progress, CancellationToken ct = default(CancellationToken))
	{
		if (files.Count == 0)
		{
			return new SendResult(Success: false, "没有要发送的文件", -1);
		}
		try
		{
			return await Task.Run(() => SendViaEngine(target, files, progress, ct), ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		catch (DllNotFoundException)
		{
			return await SendViaCli(target, files, progress, ct).ConfigureAwait(continueOnCapturedContext: false);
		}
	}

	private static SendResult SendViaEngine(DeviceInfo target, IReadOnlyList<string> files, IProgress<SendProgress>? progress, CancellationToken ct)
	{
		nint num = EngineApi.ToUtf8(target.Ip);
		// 发送时对外报的名字必须跟设置里的一致：用户改了设备名，
		// 手机端「谁发来的」就该显示新名字，而不是这台电脑的 Windows 计算机名。
		nint num2 = EngineApi.ToUtf8(AppSettings.Current.EffectiveDeviceName);
		nint num3 = Marshal.AllocHGlobal(IntPtr.Size * files.Count);
		List<nint> list = new List<nint>();
		ProgressCallback progressCallback = delegate(nint userData, TransferPhase phase, ulong written, ulong total, uint speed, nint message)
		{
			string message2 = Marshal.PtrToStringUTF8(message) ?? "";
			progress?.Report(new SendProgress(phase, written, total, speed, message2));
		};
		try
		{
			for (int num4 = 0; num4 < files.Count; num4++)
			{
				nint num5 = EngineApi.ToUtf8(files[num4]);
				list.Add(num5);
				Marshal.WriteIntPtr(num3, num4 * IntPtr.Size, num5);
			}
			int num6 = EngineApi.hse_send(num, (ushort)target.Port, num3, (nuint)files.Count, num2, progressCallback, IntPtr.Zero);
			object obj;
			switch (num6)
			{
			case 0:
				return new SendResult(Success: true, "发送完成", num6);
			default:
				obj = EngineApi.LastError();
				break;
			case -4:
				obj = "网络或对端状态不稳定，可以重试";
				break;
			}
			string text = (string)obj;
			return new SendResult(Success: false, string.IsNullOrEmpty(text) ? "发送失败" : text, num6);
		}
		finally
		{
			GC.KeepAlive(progressCallback);
			foreach (nint item in list)
			{
				EngineApi.Free(item);
			}
			EngineApi.Free(num3);
			EngineApi.Free(num);
			EngineApi.Free(num2);
		}
	}

	public static async Task<List<(DeviceInfo Target, SendResult Result)>> SendManyAsync(IReadOnlyList<DeviceInfo> targets, IReadOnlyList<string> files, Func<DeviceInfo, IProgress<SendProgress>?> progressFor, CancellationToken ct = default(CancellationToken))
	{
		return (await Task.WhenAll(targets.Select(async (DeviceInfo target) => (target: target, result: await SendAsync(target, files, progressFor(target), ct).ConfigureAwait(continueOnCapturedContext: false)))).ConfigureAwait(continueOnCapturedContext: false)).ToList();
	}

	private static async Task<SendResult> SendViaCli(DeviceInfo target, IReadOnlyList<string> files, IProgress<SendProgress>? progress, CancellationToken ct)
	{
		string text = FindCli();
		if (text == null)
		{
			return new SendResult(Success: false, "找不到引擎库，也找不到 hishare-cli.exe", -2);
		}
		progress?.Report(new SendProgress(TransferPhase.Preparing, 0uL, 0uL, 0u, "准备中"));
		string text2 = $"send --to {target.Address} --name \"{AppSettings.Current.EffectiveDeviceName}\"";
		foreach (string file in files)
		{
			text2 = text2 + " \"" + file + "\"";
		}
		ProcessStartInfo startInfo = new ProcessStartInfo
		{
			FileName = text,
			Arguments = text2,
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			StandardOutputEncoding = Encoding.UTF8,
			StandardErrorEncoding = Encoding.UTF8
		};
		try
		{
			using Process p = Process.Start(startInfo);
			if (p == null)
			{
				return new SendResult(Success: false, "无法启动发送进程", -2);
			}
			Task<string> stdout = p.StandardOutput.ReadToEndAsync();
			Task<string> stderr = p.StandardError.ReadToEndAsync();
			await p.WaitForExitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
			string text3 = await stdout.ConfigureAwait(continueOnCapturedContext: false) + "\n" + await stderr.ConfigureAwait(continueOnCapturedContext: false);
			bool flag = p.ExitCode == 0;
			progress?.Report(new SendProgress(flag ? TransferPhase.Done : TransferPhase.Failed, 0uL, 0uL, 0u, flag ? "发送完成" : "发送失败"));
			return new SendResult(flag, text3.Trim(), (!flag) ? (-2) : 0);
		}
		catch (Exception ex)
		{
			return new SendResult(Success: false, ex.Message, -2);
		}
	}

	private static string? FindCli()
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(AppContext.BaseDirectory);
		for (int i = 0; i < 6; i++)
		{
			if (directoryInfo == null)
			{
				break;
			}
			string text = Path.Combine(directoryInfo.FullName, "hishare-cli.exe");
			if (File.Exists(text))
			{
				return text;
			}
			directoryInfo = directoryInfo.Parent;
		}
		return null;
	}

	public static void Cancel()
	{
		try
		{
			EngineApi.hse_cancel();
		}
		catch
		{
		}
	}
}
