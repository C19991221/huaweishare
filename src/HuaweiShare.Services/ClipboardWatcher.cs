using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Windows.ApplicationModel.DataTransfer;

namespace HuaweiShare.Services;

/// <summary>
/// 手机把纯文本分享过来时，引擎直接塞进系统剪贴板、不落文件，
/// transfers.log 里只留一行"已复制到剪贴板（N 字）"，用户过一会儿就不知道内容是什么了。
///
/// 这里盯着 transfers.log，一旦发现新出现的剪贴板记录，就趁内容还在剪贴板里把它留下来，
/// 记进 <see cref="HistoryStore"/> 的剪贴板档案，历史界面才能把内容显示出来。
///
/// 注意：WinRT 的 Clipboard API 必须在 STA 线程调用，后台 MTA 线程读会被拒绝，
/// 所以读取动作一律投递到 UI 线程执行。
/// </summary>
public static class ClipboardWatcher
{
	private static int _lines;

	private static DateTime _logWrite = DateTime.MinValue;

	private static CancellationTokenSource? _cts;

	private static readonly object Gate = new object();

	private static DispatcherQueue? _ui;

	public static void Attach(DispatcherQueue ui)
	{
		_ui = ui;
	}

	public static void Start()
	{
		lock (Gate)
		{
			if (_cts != null)
			{
				return;
			}
			_cts = new CancellationTokenSource();
			CancellationToken token = _cts.Token;
			_lines = CountLines();
			Task.Run(delegate
			{
				Loop(token);
			}, token);
		}
	}

	public static void Stop()
	{
		lock (Gate)
		{
			try
			{
				_cts?.Cancel();
			}
			catch
			{
			}
			_cts = null;
		}
	}

	private static int CountLines()
	{
		try
		{
			string path = HistoryService.LogPath;
			if (!File.Exists(path))
			{
				return 0;
			}
			_logWrite = File.GetLastWriteTimeUtc(path);
			return File.ReadAllLines(path).Length;
		}
		catch
		{
			return 0;
		}
	}

	private static async void Loop(CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				await Task.Delay(1500, token);
			}
			catch
			{
				return;
			}
			if (token.IsCancellationRequested)
			{
				return;
			}
			try
			{
				Scan();
			}
			catch (Exception ex)
			{
				HuaweiShare.MainWindow.Log("剪贴板监听异常: " + ex.Message);
			}
		}
	}

	private static void Scan()
	{
		string path = HistoryService.LogPath;
		if (!File.Exists(path))
		{
			return;
		}
		DateTime write = File.GetLastWriteTimeUtc(path);
		if (write == _logWrite)
		{
			return;
		}
		_logWrite = write;
		string[] all = File.ReadAllLines(path);
		if (all.Length <= _lines)
		{
			// 被截断/轮转了，重新对齐
			_lines = all.Length;
			return;
		}
		List<string> fresh = all.Skip(_lines).ToList();
		_lines = all.Length;
		bool wanted = false;
		foreach (string line in fresh)
		{
			if (string.IsNullOrWhiteSpace(line) || line.StartsWith("时间\t"))
			{
				continue;
			}
			string[] cells = line.Split('\t');
			if (cells.Length < 10 || cells[1] != "接收")
			{
				continue;
			}
			if (cells[9].IndexOf("剪贴板", StringComparison.Ordinal) < 0)
			{
				continue;
			}
			wanted = true;
		}
		if (!wanted)
		{
			return;
		}
		string text = ReadOnUi(1200);
		if (string.IsNullOrEmpty(text))
		{
			HuaweiShare.MainWindow.Log("剪贴板监听: 读到空内容，可能已被覆盖");
			return;
		}
		HistoryStore.RecordClipboard(text);
		HuaweiShare.MainWindow.Log("已留存剪贴板内容: " + text.Length + " 字");
		SaveAsFile(text);
	}

	/// <summary>
	/// 把剪贴板内容同时存一份 .txt 到收件目录。
	///
	/// 引擎收到名为 "Huawei Share.txt" 的文件时会把它当剪贴板、直接塞进系统剪贴板，
	/// 但不落盘 —— 用户只看到一个「已复制到剪贴板」的 toast，过会儿就找不到内容了。
	/// 这里补一个真实文件出来，用户要的就是「能看见文件」。
	/// </summary>
	private static void SaveAsFile(string text)
	{
		try
		{
			if (!AppSettings.Current.ClipboardToFile)
			{
				return;
			}
			string dir = AppSettings.Current.EffectiveReceiveDir;
			Directory.CreateDirectory(dir);
			// 同一秒内收到两段文本时用 -2、-3 区分，不覆盖。
			string baseName = "剪贴板-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
			string file = Path.Combine(dir, baseName + ".txt");
			int n = 2;
			while (File.Exists(file))
			{
				file = Path.Combine(dir, baseName + "-" + n + ".txt");
				n++;
			}
			// 带 BOM 的 UTF-8：记事本、Excel 打开中文都不乱码。
			File.WriteAllText(file, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
			HuaweiShare.MainWindow.Log("剪贴板已另存: " + file);
		}
		catch (Exception ex)
		{
			HuaweiShare.MainWindow.Log("剪贴板另存失败: " + ex.Message);
		}
	}

	/// <summary>把读取动作投递到 UI 线程（STA）执行，最多等 timeoutMs。</summary>
	private static string? ReadOnUi(int timeoutMs)
	{
		DispatcherQueue? ui = _ui;
		if (ui == null)
		{
			return null;
		}
		string? result = null;
		using (ManualResetEventSlim done = new ManualResetEventSlim(false))
		{
			if (!ui.TryEnqueue(delegate
			{
				try
				{
					result = ReadClipboard();
				}
				catch
				{
				}
				finally
				{
					try
					{
						done.Set();
					}
					catch
					{
					}
				}
			}))
			{
				return null;
			}
			if (!done.Wait(timeoutMs))
			{
				return null;
			}
		}
		return result;
	}

	/// <summary>读系统剪贴板文本（必须在 UI/STA 线程调用）。</summary>
	public static string? ReadClipboard()
	{
		for (int attempt = 0; attempt < 3; attempt++)
		{
			try
			{
				DataPackageView view = Clipboard.GetContent();
				if (view.Contains(StandardDataFormats.Text))
				{
					Task<string> task = view.GetTextAsync().AsTask();
					if (task.Wait(600))
					{
						return task.Result;
					}
				}
				return null;
			}
			catch
			{
				Thread.Sleep(100);
			}
		}
		return null;
	}

	/// <summary>把一段文本重新放回剪贴板（同样应在 UI 线程调用）。</summary>
	public static bool WriteClipboard(string text)
	{
		try
		{
			DataPackage package = new DataPackage
			{
				RequestedOperation = DataPackageOperation.Copy
			};
			package.SetText(text ?? "");
			Clipboard.SetContent(package);
			Clipboard.Flush();
			return true;
		}
		catch
		{
			return false;
		}
	}
}
