using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HuaweiShare.HuaweiShare_XamlTypeInfo;
using HuaweiShare.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using WinRT;
using WinRT.HuaweiShareVtableClasses;
using WinRT.Interop;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace HuaweiShare;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IApplicationOverrides")]
[WinRTExposedType(typeof(HuaweiShare_AppWinRTTypeDetails))]
public class App : Application, IXamlMetadataProvider
{
	private Window? _window;

	private FloatingDropWindow? _floating;

	private TrayIcon? _tray;

	private IpcServer? _ipc;

	private readonly string[] _startupArgs;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private XamlMetaDataProvider __appProvider;

	public static Window? MainWindow { get; private set; }

	public static MainWindow? MainWindowWindow => MainWindow as MainWindow;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	private XamlMetaDataProvider _AppProvider
	{
		get
		{
			if (__appProvider == null)
			{
				__appProvider = new XamlMetaDataProvider();
			}
			return __appProvider;
		}
	}

	public App(string[] args)
	{
		_startupArgs = args ?? Array.Empty<string>();
		InitializeComponent();
	}

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		UnhandledException += delegate(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
		{
			try
			{
				HuaweiShare.MainWindow.Log("未处理异常: " + e.Exception);
			}
			catch
			{
			}
			e.Handled = true;
			try
			{
				ToastWindow.Push("出错了", e.Message ?? "未知错误", isError: true);
			}
			catch
			{
			}
		};
		// 老版本把自启项写成「wscript + 写死路径的 vbs」，升级上来必须顺手纠正，
		// 否则用户会以为自启开着、其实开机什么都不发生。
		AutostartService.RepairIfNeeded();
		MainWindow window = new MainWindow();
		_window = window;
		MainWindow = window;
		SetupTray();
		_ipc = new IpcServer(delegate(string[] files, string target)
		{
			window.DispatchFiles(files, target);
		}, delegate(string cmd)
		{
			window.DispatcherQueue.TryEnqueue(delegate
			{
				if (cmd == "float")
				{
					AppSettings.Current.FloatingVisible = true;
					AppSettings.Current.Save();
					SetFloatingVisible(on: true);
				}
				else
				{
					window.ShowFromTray();
				}
			});
		});
		_ipc.Start();
		EngineCallbacks.Register(window.DispatcherQueue);
		string[] array = Ipc.NormalizeFiles(_startupArgs);
		bool trayMode = _startupArgs.Any((string a) => a.Equals(Program.TrayArgument, StringComparison.OrdinalIgnoreCase));
		// 启动参数里「看起来是要发文件」时，无论文件最终能不能取到，都必须走发送路径。
		// 老实现只看 NormalizeFiles 的结果，文件取不到就当「没有文件」→ 弹主窗口，
		// 这就是用户说的「右键分享在部分文件、文件夹时只会打开主页面」。
		bool hasFileIntent = Ipc.FileArguments(_startupArgs).Length != 0;
		if (array.Length != 0)
		{
			// 首实例也要认 --to：右键菜单点具体设备时是这条路径（没有旧实例在跑）。
			window.DispatchFiles(array, Ipc.ExtractTarget(_startupArgs));
		}
		else if (hasFileIntent)
		{
			// 有意图但取不到文件：明确告诉用户，而不是默默把主窗口怼出来。
			string[] raw = Ipc.FileArguments(_startupArgs);
			HuaweiShare.MainWindow.Log("启动参数里没有可用文件：" + string.Join(" | ", raw));
			try
			{
				ToastWindow.Push("没能读取要发送的文件", string.Join("、", raw.Select((string f) => Path.GetFileName(f))), isError: true);
			}
			catch
			{
			}
		}
		else if (!trayMode)
		{
			try
			{
				window.ShowFromTray();
			}
			catch
			{
			}
		}
		// 开机自启（--tray）时不弹窗口，只留任务栏图标；用户点图标才展开。
		_ = RestoreFloatingAsync(window.DispatcherQueue);
		AppSettings.Current.Save();
		ReceiveWatcher.Instance.Attach(window.DispatcherQueue);
		ClipboardWatcher.Attach(window.DispatcherQueue);
		ClipboardWatcher.Start();
		ReceiveWatcher.Instance.FileCompleted += delegate(string path)
		{
			try
			{
				string name = Path.GetFileName(path);
				long size = 0L;
				try
				{
					FileInfo info = new FileInfo(path);
					if (info.Exists)
					{
						size = info.Length;
					}
				}
				catch
				{
				}
				// 明确告诉用户存到哪里了：这条是接收文件唯一的"落点"提示。
				ToastWindow.Push("已收到 " + name, "保存到 " + path + (size > 0 ? "（" + SendProgress.HumanSize((ulong)size) + "）" : ""));
				HuaweiShare.MainWindow.Log("接收落盘: " + path);
			}
			catch (Exception ex)
			{
				WriteTrayLog("接收提示失败: " + ex.Message);
			}
		};
		ReceiveWatcher.Instance.Completed += delegate(string dir)
		{
			if (AppSettings.Current.OpenFolderAfterReceive)
			{
				// 目录已经开着就把那个窗口拉前面，不再开第二个。
				ExplorerWindow.OpenOrFocus(dir);
			}
		};
		Task.Run(delegate
		{
			try
			{
				if (!ReceiverService.IsRunning)
				{
					ReceiverService.Start(AppSettings.Current.EffectiveReceiveDir, AppSettings.Current.EffectiveDeviceName, ReceiverService.DefaultPort);
				}
			}
			catch
			{
			}
		});
	}

	private void SetupTray()
	{
		try
		{
			_tray = new TrayIcon("HuaweiShare · 正在接收", TrayIconPaths.ForCurrentTheme());
			_tray.ShowRequested += delegate
			{
				if (_window is MainWindow mainWindow)
				{
					mainWindow.ShowFromTray();
				}
			};
			_tray.ReceiveToggled += delegate(bool on)
			{
				try
				{
					if (on)
					{
						ReceiverService.Start(null, null, 5684);
					}
					else
					{
						ReceiverService.Stop();
					}
					_tray.SetTooltip(on ? "HuaweiShare · 正在接收" : "HuaweiShare · 已停止接收");
				}
				catch
				{
				}
			};
			_tray.OpenDestRequested += delegate
			{
				try
				{
					string text = EngineApi.ReadString(EngineApi.hse_current_dest());
					if (!string.IsNullOrEmpty(text))
					{
						Process.Start(new ProcessStartInfo
						{
							FileName = text,
							UseShellExecute = true
						});
					}
				}
				catch
				{
				}
			};
			_tray.ExitRequested += delegate
			{
				QuitApp();
			};
			_tray.PickDestRequested += async delegate
			{
				try
				{
					await PickDestAsync();
				}
				catch (Exception ex2)
				{
					WriteTrayLog("选目录失败: " + ex2.Message);
				}
			};
			_tray.HistoryFileRequested += delegate
			{
				try
				{
					string text = EngineApi.ReadString(EngineApi.hse_history_path());
					if (!string.IsNullOrEmpty(text) && File.Exists(text))
					{
						Process.Start(new ProcessStartInfo
						{
							FileName = text,
							UseShellExecute = true
						});
					}
				}
				catch
				{
				}
			};
			_tray.AboutRequested += delegate
			{
				if (_window is MainWindow mainWindow)
				{
					mainWindow.ShowAbout();
				}
			};
			_tray.AutoAcceptToggled += delegate(bool on)
			{
				try
				{
					EngineApi.hse_set_auto_accept(on ? 1 : 0);
					ToastWindow.Push(on ? "自动接收已开启" : "自动接收已关闭", on ? "同网段设备发来的文件将直接保存，不再弹确认框" : "以后收到文件会先问你");
				}
				catch
				{
				}
			};
			_tray.AutostartToggled += delegate(bool on)
			{
				try
				{
					AutostartService.SetEnabled(on);
					ToastWindow.Push(on ? "开机自启已开启" : "开机自启已关闭", on ? "下次登录 Windows 时自动在后台运行" : "登录时不再自动启动");
				}
				catch
				{
				}
			};
			_tray.SendFilesRequested += delegate(DeviceInfo dev)
			{
				try
				{
					FileOpenPicker fileOpenPicker = new FileOpenPicker();
					InitializeWithWindow.Initialize(fileOpenPicker, WindowNative.GetWindowHandle(_window));
					fileOpenPicker.FileTypeFilter.Add("*");
					SendPickedAsync(fileOpenPicker, dev);
				}
				catch
				{
				}
			};
			_tray.SendClipboardRequested += delegate(DeviceInfo dev)
			{
				SendClipboardAsync(dev);
			};
			_tray.SendAllRequested += delegate(List<DeviceInfo> targets)
			{
				try
				{
					FileOpenPicker fileOpenPicker = new FileOpenPicker();
					InitializeWithWindow.Initialize(fileOpenPicker, WindowNative.GetWindowHandle(_window));
					fileOpenPicker.FileTypeFilter.Add("*");
					SendAllAsync(fileOpenPicker, targets);
				}
				catch
				{
				}
			};
		}
		catch (Exception ex)
		{
			WriteTrayLog(ex.ToString());
		}
	}

	/// <summary>把一批文件发到明确点名的设备（右键菜单点了某台手机走这里）。</summary>
	public static async void SendFilesToAsync(DeviceInfo dev, List<string> paths)
	{
		try
		{
			App app = (App)Application.Current;
			await app.SendToAsync(dev, paths);
		}
		catch (Exception ex)
		{
			HuaweiShare.MainWindow.Log("发送到指定设备失败: " + ex);
			ToastWindow.Push("发送失败", ex.Message, isError: true);
		}
	}

	private async Task RestoreFloatingAsync(Microsoft.UI.Dispatching.DispatcherQueue queue)
	{
		await Task.Yield();
		try
		{
			if (AppSettings.Current.FloatingVisible)
			{
				SetFloatingVisible(on: true);
			}
		}
		catch (Exception ex)
		{
			WriteTrayLog("恢复悬浮窗失败: " + ex.Message);
		}
	}

	public static void SetFloatingVisible(bool on)
	{
		if (!(MainWindow is MainWindow mainWindow))
		{
			return;
		}
		if (!on)
		{
			FloatingDropWindow.Instance?.HideWindow();
			AppSettings.Current.FloatingVisible = false;
			AppSettings.Current.Save();
			return;
		}
		mainWindow.DispatcherQueue.TryEnqueue(delegate
		{
			try
			{
				App app = (App)Application.Current;
				if (app._floating == null || app._floating.IsClosed)
				{
					app._floating = new FloatingDropWindow();
				}
				app._floating.RefreshBound();
				app._floating.ShowWindow();
				AppSettings.Current.FloatingVisible = true;
				AppSettings.Current.Save();
			}
			catch (Exception ex)
			{
				WriteTrayLog("显示悬浮窗失败: " + ex.Message);
			}
		});
	}

	/// <summary>
	/// 正在真正退出（不是收进托盘）。主窗口的 Closing 里靠它区分
	/// 「点 X 收起来」和「菜单 → 退出」——后者必须放行，否则退不掉。
	/// </summary>
	public static bool IsQuitting { get; private set; }

	/// <summary>退出程序（托盘「退出」和菜单「文件 → 退出」共用）。</summary>
	internal void QuitApp()
	{
		IsQuitting = true;
		try
		{
			_ipc?.Stop();
		}
		catch
		{
		}
		try
		{
			FloatingDropWindow.Instance?.CloseWindow();
		}
		catch
		{
		}
		try
		{
			ReceiverService.Stop();
		}
		catch
		{
		}
		try
		{
			_tray?.Dispose();
			_tray = null;
		}
		catch
		{
		}
		Environment.Exit(0);
	}

	private static void WriteTrayLog(string text)
	{
		try
		{
			File.AppendAllText(Path.Combine(Path.GetTempPath(), "hshare-tray.log"), $"[{DateTime.Now:HH:mm:ss}] {text}\r\n");
		}
		catch
		{
		}
	}

	private async Task PickDestAsync()
	{
		FolderPicker folderPicker = new FolderPicker();
		InitializeWithWindow.Initialize(folderPicker, WindowNative.GetWindowHandle(_window));
		folderPicker.SuggestedStartLocation = PickerLocationId.Downloads;
		StorageFolder storageFolder = await folderPicker.PickSingleFolderAsync();
		if (!(storageFolder == null))
		{
			nint num = EngineApi.ToUtf8(storageFolder.Path);
			try
			{
				EngineApi.hse_set_dest(num);
			}
			finally
			{
				EngineApi.Free(num);
			}
			ToastWindow.Push("收件目录已更新", storageFolder.Path);
		}
	}

	private async Task SendPickedAsync(FileOpenPicker picker, DeviceInfo dev)
	{
		IReadOnlyList<StorageFile> readOnlyList = await picker.PickMultipleFilesAsync();
		if (readOnlyList.Count != 0)
		{
			List<string> paths = readOnlyList.Select((StorageFile f) => f.Path).ToList();
			await SendToAsync(dev, paths);
		}
	}

	private async Task SendClipboardAsync(DeviceInfo dev)
	{
		string text;
		try
		{
			DataPackageView content = Clipboard.GetContent();
			text = ((!content.Contains(StandardDataFormats.Text)) ? "" : (await content.GetTextAsync()));
		}
		catch
		{
			text = "";
		}
		if (string.IsNullOrWhiteSpace(text))
		{
			ToastWindow.Push("剪贴板是空的", "先复制一段文字再试", isError: true);
			return;
		}
		try
		{
			string text2 = Path.Combine(Path.GetTempPath(), $"剪贴板-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
			File.WriteAllText(text2, text, Encoding.UTF8);
			await SendToAsync(dev, new List<string> { text2 });
		}
		catch (Exception ex)
		{
			ToastWindow.Push("发送剪贴板失败", ex.Message, isError: true);
		}
	}

	private async Task SendToAsync(DeviceInfo dev, List<string> paths)
	{
		if (FloatingDropWindow.Instance != null && AppSettings.Current.FloatingVisible)
		{
			FloatingDropWindow.Instance.ShowWindow();
			// 必须把 dev 一起传下去。悬浮窗自己只认「绑定设备」，
			// 不传的话右键菜单点名的设备会被丢掉，文件发到别的机器上（或者干脆没发）。
			await FloatingDropWindow.Instance.SendPathsAsync(paths, dev);
			return;
		}
		TransferCardWindow card = new TransferCardWindow(dev.Name);
		card.ShowCard();
		ulong total = 0uL;
		foreach (string path in paths)
		{
			try
			{
				if (File.Exists(path))
				{
					total += (ulong)new FileInfo(path).Length;
				}
			}
			catch
			{
			}
		}
		Progress<SendProgress> progress = new Progress<SendProgress>(delegate(SendProgress p)
		{
			if (p.Phase == TransferPhase.Running)
			{
				card.UpdateProgress(p.Percent, string.IsNullOrEmpty(p.SizeText) ? p.SpeedText : (p.SizeText + "  " + p.SpeedText));
			}
		});
		SendResult sendResult = await SendService.SendAsync(dev, paths, progress);
		if (sendResult.Success)
		{
			card.ShowDone(SendProgress.HumanSize(total));
			ToastWindow.Push("发送完成", Path.GetFileName(paths[0]) + " 已发给 " + dev.Name);
		}
		else
		{
			card.ShowFailed(sendResult.Message);
			ToastWindow.Push("发送失败", sendResult.Message, isError: true);
		}
	}

	private async Task SendAllAsync(FileOpenPicker picker, List<DeviceInfo> targets)
	{
		IReadOnlyList<StorageFile> readOnlyList = await picker.PickMultipleFilesAsync();
		if (readOnlyList.Count == 0 || targets.Count == 0)
		{
			return;
		}
		List<string> paths = readOnlyList.Select((StorageFile f) => f.Path).ToList();
		ulong total = 0uL;
		foreach (string item in paths)
		{
			try
			{
				if (File.Exists(item))
				{
					total += (ulong)new FileInfo(item).Length;
				}
			}
			catch
			{
			}
		}
		Dictionary<string, TransferCardWindow> cards = new Dictionary<string, TransferCardWindow>();
		foreach (DeviceInfo target in targets)
		{
			TransferCardWindow transferCardWindow = new TransferCardWindow(target.Name);
			transferCardWindow.ShowCard();
			cards[target.Address] = transferCardWindow;
		}
		TransferCardWindow card;
		List<(DeviceInfo, SendResult)> list = await SendService.SendManyAsync(targets, paths, (DeviceInfo target) => (!cards.TryGetValue(target.Address, out card)) ? null : new Progress<SendProgress>(delegate(SendProgress p)
		{
			if (p.Phase == TransferPhase.Running)
			{
				card.UpdateProgress(p.Percent, string.IsNullOrEmpty(p.SizeText) ? p.SpeedText : (p.SizeText + "  " + p.SpeedText));
			}
		}));
		int num = list.Count<(DeviceInfo, SendResult)>(((DeviceInfo Target, SendResult Result) r) => r.Result.Success);
		foreach (var (deviceInfo, sendResult) in list)
		{
			if (cards.TryGetValue(deviceInfo.Address, out TransferCardWindow value))
			{
				if (sendResult.Success)
				{
					value.ShowDone(SendProgress.HumanSize(total));
				}
				else
				{
					value.ShowFailed(sendResult.Message);
				}
			}
		}
		if (num == list.Count)
		{
			ToastWindow.Push("全部发送完成", $"{paths.Count} 个文件已发给 {num} 台设备");
		}
		else if (num > 0)
		{
			ToastWindow.Push("部分发送成功", $"{num}/{list.Count} 台成功", isError: true);
		}
		else
		{
			ToastWindow.Push("发送失败", "所有设备都没发出去", isError: true);
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("ms-appx:///App.xaml");
			Application.LoadComponent(this, resourceLocator);
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public IXamlType GetXamlType(Type type)
	{
		return _AppProvider.GetXamlType(type);
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public IXamlType GetXamlType(string fullName)
	{
		return _AppProvider.GetXamlType(fullName);
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public XmlnsDefinition[] GetXmlnsDefinitions()
	{
		return _AppProvider.GetXmlnsDefinitions();
	}
}

