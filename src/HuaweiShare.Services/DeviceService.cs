using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace HuaweiShare.Services;

public static class DeviceService
{
	private enum DeviceSource
	{
		Scan,
		Live
	}

	private static readonly SemaphoreSlim ScanLock = new SemaphoreSlim(1, 1);

	public static async Task<List<DeviceInfo>> FindDevicesAsync(int seconds = 5, int pollRounds = 6, CancellationToken ct = default(CancellationToken), bool allowLogFallback = true)
	{
		for (int i = 0; i < pollRounds; i++)
		{
			List<DeviceInfo> list = ReadLiveDevices();
			if (list.Count > 0)
			{
				return list;
			}
			if (ct.IsCancellationRequested)
			{
				break;
			}
			try
			{
				await Task.Delay(600, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
			catch (OperationCanceledException)
			{
				break;
			}
		}
		if (!ReceiverService.IsRunning)
		{
			try
			{
				List<DeviceInfo> list2 = await ScanAsync(seconds, ct, allowLogFallback).ConfigureAwait(continueOnCapturedContext: false);
				if (list2.Count > 0)
				{
					return list2;
				}
			}
			catch
			{
			}
		}
		// 界面上的「在线设备」必须是引擎实时表，不能回落到历史日志：
		// 日志里保留的是开机以来所有发现过的设备，拿它当在线列表会让离线设备永远挂在界面上。
		return allowLogFallback ? ReadFromLog() : new List<DeviceInfo>();
	}

	public static async Task<List<DeviceInfo>> ScanAsync(int seconds = 6, CancellationToken ct = default(CancellationToken), bool allowLogFallback = true)
	{
		if (ReceiverService.IsRunning)
		{
			List<DeviceInfo> list = ReadLiveDevices();
			if (list.Count > 0)
			{
				return list;
			}
		}
		if (!(await ScanLock.WaitAsync(0, ct).ConfigureAwait(continueOnCapturedContext: false)))
		{
			return new List<DeviceInfo>();
		}
		try
		{
			List<DeviceInfo> scanned = await Task.Run(() => ReadDeviceBuffer(DeviceSource.Scan, seconds), ct).ConfigureAwait(continueOnCapturedContext: false);
			if (scanned.Count > 0 || !allowLogFallback)
			{
				return scanned;
			}
			return ReadFromLog();
		}
		catch (DllNotFoundException)
		{
			return allowLogFallback ? ReadFromLog() : new List<DeviceInfo>();
		}
		catch (Exception)
		{
			return allowLogFallback ? ReadFromLog() : new List<DeviceInfo>();
		}
		finally
		{
			ScanLock.Release();
		}
	}

	public static List<DeviceInfo> ReadLiveDevices()
	{
		try
		{
			return ReadDeviceBuffer(DeviceSource.Live);
		}
		catch
		{
			return new List<DeviceInfo>();
		}
	}

	/// <summary>
	/// 和 <see cref="ReadLiveDevices"/> 一样读引擎实时表，但**区分「读了、确实一台都没有」和「读取失败」**：
	/// 失败返回 null，调用方据此决定是清空列表还是保持原样。
	/// 实时表为空是正常状态（对方关掉华为分享、关 Wi-Fi 都会走到这里），
	/// 不能拿它当失败处理，否则离线设备会永远赖在界面上。
	/// </summary>
	public static List<DeviceInfo>? TryReadLiveDevices()
	{
		try
		{
			List<DeviceInfo> list = ReadDeviceBuffer(DeviceSource.Live);
			foreach (DeviceInfo d in list)
			{
				d.IsOnline = true;
			}
			return list;
		}
		catch
		{
			return null;
		}
	}

	private const int MaxDevices = 64;

	private static List<DeviceInfo> ReadDeviceBuffer(DeviceSource source, int seconds = 0)
	{
		int num = Marshal.SizeOf<NativeDevice>();
		nint num2 = Marshal.AllocHGlobal(MaxDevices * num);
		try
		{
			nuint written;
			int num3 = ((source == DeviceSource.Scan) ? EngineApi.hse_scan((uint)seconds, num2, (nuint)MaxDevices, out written) : EngineApi.hse_live_devices(num2, (nuint)MaxDevices, out written));
			if (num3 < 0)
			{
				throw new InvalidOperationException(EngineApi.LastError());
			}
			int num4 = (int)((UIntPtr)written).ToUInt64();
			if (num4 < 0)
			{
				num4 = 0;
			}
			if (num4 > MaxDevices)
			{
				num4 = MaxDevices;
			}
			List<DeviceInfo> list = new List<DeviceInfo>(num4);
			for (int i = 0; i < num4; i++)
			{
				NativeDevice nativeDevice = Marshal.PtrToStructure<NativeDevice>(num2 + i * num);
				DeviceInfo deviceInfo = new DeviceInfo
				{
					Name = ReadNative(nativeDevice.Name),
					Id = ReadNative(nativeDevice.Id),
					Ip = ReadNative(nativeDevice.Ip),
					Port = nativeDevice.Port,
					Kind = (DeviceKind)nativeDevice.Kind,
					Accepts = (nativeDevice.Accepts != 0),
					IsOnline = true
				};
				if (deviceInfo.Port <= 0 || deviceInfo.Port > 65535)
				{
					deviceInfo.Port = 5684;
				}
				if (string.IsNullOrEmpty(deviceInfo.Name))
				{
					deviceInfo.Name = deviceInfo.Ip;
				}
				list.Add(deviceInfo);
			}
			return list;
		}
		finally
		{
			EngineApi.Free(num2);
		}
	}

	private static List<DeviceInfo> ScanViaEngine(int seconds)
	{
		List<DeviceInfo> list = ReadDeviceBuffer(DeviceSource.Scan, seconds);
		if (list.Count <= 0)
		{
			return ReadFromLog();
		}
		return list;
	}

	/// <summary>主动扫一次局域网（调用方要的是「现在在线的设备」，所以不回落到历史日志）。</summary>
	public static Task<List<DeviceInfo>> ScanNowAsync(int seconds = 6, CancellationToken ct = default(CancellationToken))
	{
		return FindDevicesAsync(seconds, 2, ct, allowLogFallback: false);
	}

	private static string ReadNative(nint ptr)
	{
		object obj;
		if (ptr != IntPtr.Zero)
		{
			obj = Marshal.PtrToStringUTF8(ptr);
			if (obj == null)
			{
				return "";
			}
		}
		else
		{
			obj = "";
		}
		return (string)obj;
	}

	public static async Task<bool> IsOnlineAsync(DeviceInfo dev, int timeoutMs = 500)
	{
		try
		{
			nint num = EngineApi.ToUtf8(dev.Ip);
			try
			{
				return EngineApi.hse_probe(num, (ushort)dev.Port, (uint)timeoutMs) == 1;
			}
			finally
			{
				EngineApi.Free(num);
			}
		}
		catch
		{
			try
			{
				using TcpClient client = new TcpClient();
				Task task = client.ConnectAsync(dev.Ip, dev.Port);
				if (await Task.WhenAny(task, Task.Delay(timeoutMs)).ConfigureAwait(continueOnCapturedContext: false) != task)
				{
					return false;
				}
				await task.ConfigureAwait(continueOnCapturedContext: false);
				return client.Connected;
			}
			catch
			{
				return false;
			}
		}
	}

	public static List<DeviceInfo> ReadFromLog()
	{
		string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HiShare");
		List<string> list = new List<string>();
		string text = Path.Combine(path, "hishare.log.1");
		string text2 = Path.Combine(path, "hishare.log");
		if (File.Exists(text))
		{
			list.Add(text);
		}
		if (File.Exists(text2))
		{
			list.Add(text2);
		}
		Dictionary<string, DeviceInfo> map = new Dictionary<string, DeviceInfo>();
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			string[] array;
			try
			{
				array = File.ReadAllLines(item);
			}
			catch
			{
				continue;
			}
			string[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				Match match = Regex.Match(array2[i], "\\[发现\\]\\s+(.+?)\\s+\\((phone|tablet|computer)\\)\\s+@\\s+([0-9.]+):(\\d+)(?:\\s+id=(\\S+))?");
				if (match.Success)
				{
					string value = match.Groups[3].Value;
					string text3 = "ip:" + value;
					if (!map.ContainsKey(text3))
					{
						list2.Add(text3);
					}
					map[text3] = new DeviceInfo
					{
						Name = match.Groups[1].Value,
						Kind = KindFromLog(match.Groups[2].Value),
						Ip = value,
						Port = int.Parse(match.Groups[4].Value),
						Id = match.Groups[5].Value
					};
				}
			}
		}
		return list2.Select((string k) => map[k]).ToList();
	}

	/// <summary>把日志里的 kind 文字换成枚举。</summary>
	private static DeviceKind KindFromLog(string text)
	{
		switch (text)
		{
		case "phone":
			return DeviceKind.Phone;
		case "tablet":
			return DeviceKind.Tablet;
		case "computer":
			return DeviceKind.Computer;
		default:
			return DeviceKind.Unknown;
		}
	}
}
