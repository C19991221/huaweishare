using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HuaweiShare.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using WinRT;
using WinRT.HuaweiShareVtableClasses;
using WinRT.Interop;
using Windows.Graphics;

namespace HuaweiShare;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.Markup.IComponentConnector")]
[WinRTExposedType(typeof(HuaweiShare_ToastWindowWinRTTypeDetails))]
public sealed class SendPopupWindow : Window, IComponentConnector
{
	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private interface ISendPopupWindow_Bindings
	{
		void Initialize();

		void Update();

		void StopTracking();

		void DisconnectUnloadedObject(int connectionId);
	}

	private interface ISendPopupWindow_BindingsScopeConnector
	{
		WeakReference Parent { get; set; }

		bool ContainsElement(int connectionId);

		void RegisterForElementConnection(int connectionId, IComponentConnector connector);
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	private static class XamlBindingSetters
	{
		public static void Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(TextBlock obj, string value, string targetNullValue)
		{
			if (value == null && targetNullValue != null)
			{
				value = targetNullValue;
			}
			obj.Text = value ?? string.Empty;
		}

		public static void Set_Microsoft_UI_Xaml_Controls_FontIcon_Glyph(FontIcon obj, string value, string targetNullValue)
		{
			if (value == null && targetNullValue != null)
			{
				value = targetNullValue;
			}
			obj.Glyph = value ?? string.Empty;
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	[WinRTRuntimeClassName("Microsoft.UI.Xaml.IDataTemplateExtension")]
	[WinRTExposedType(typeof(HuaweiShare_SendPopupWindow_SendPopupWindow_obj15_BindingsWinRTTypeDetails))]
	private class SendPopupWindow_obj15_Bindings : IDataTemplateExtension, IDataTemplateComponent, IComponentConnector, ISendPopupWindow_Bindings
	{
		private DeviceInfo dataRoot;

		private bool initialized;

		private const int NOT_PHASED = int.MinValue;

		private const int DATA_CHANGED = 1073741824;

		private bool removedDataContextHandler;

		private WeakReference obj15;

		private TextBlock obj16;

		private TextBlock obj17;

		private FontIcon obj18;

		public void Connect(int connectionId, object target)
		{
			switch (connectionId)
			{
			case 15:
				obj15 = new WeakReference(target.As<Grid>());
				break;
			case 16:
				obj16 = target.As<TextBlock>();
				break;
			case 17:
				obj17 = target.As<TextBlock>();
				break;
			case 18:
				obj18 = target.As<FontIcon>();
				break;
			}
		}

		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
		[DebuggerNonUserCode]
		public IComponentConnector GetBindingConnector(int connectionId, object target)
		{
			return null;
		}

		public void DataContextChangedHandler(FrameworkElement sender, DataContextChangedEventArgs args)
		{
			if (SetDataRoot(args.NewValue))
			{
				Update();
			}
		}

		public bool ProcessBinding(uint phase)
		{
			throw new NotImplementedException();
		}

		public int ProcessBindings(ContainerContentChangingEventArgs args)
		{
			int nextPhase = -1;
			ProcessBindings(args.Item, args.ItemIndex, (int)args.Phase, out nextPhase);
			return nextPhase;
		}

		public void ResetTemplate()
		{
			Recycle();
		}

		public void ProcessBindings(object item, int itemIndex, int phase, out int nextPhase)
		{
			nextPhase = -1;
			if (phase == 0)
			{
				nextPhase = -1;
				SetDataRoot(item);
				if (!removedDataContextHandler)
				{
					removedDataContextHandler = true;
					Grid grid = obj15.Target as Grid;
					if (grid != null)
					{
						grid.DataContextChanged -= DataContextChangedHandler;
					}
				}
				initialized = true;
			}
			Update_(item.As<DeviceInfo>(), 1 << phase);
		}

		public void Recycle()
		{
		}

		public void Initialize()
		{
			if (!initialized)
			{
				Update();
			}
		}

		public void Update()
		{
			Update_(dataRoot, int.MinValue);
			initialized = true;
		}

		public void StopTracking()
		{
		}

		public void DisconnectUnloadedObject(int connectionId)
		{
			throw new ArgumentException("No unloadable elements to disconnect.");
		}

		public bool SetDataRoot(object newDataRoot)
		{
			if (newDataRoot != null)
			{
				dataRoot = newDataRoot.As<DeviceInfo>();
				return true;
			}
			return false;
		}

		private void Update_(DeviceInfo obj, int phase)
		{
			if (obj != null && (phase & -2147483647) != 0)
			{
				Update_Name(obj.Name, phase);
				Update_Subtitle(obj.Subtitle, phase);
				Update_Glyph(obj.Glyph, phase);
			}
		}

		private void Update_Name(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(obj16, obj, null);
			}
		}

		private void Update_Subtitle(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(obj17, obj, null);
			}
		}

		private void Update_Glyph(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_FontIcon_Glyph(obj18, obj, null);
			}
		}
	}

	private static SendPopupWindow? _instance;

	private readonly ObservableCollection<DeviceInfo> _devices = new ObservableCollection<DeviceInfo>();

	private readonly List<string> _files = new List<string>();

	private CancellationTokenSource? _sendCts;

	private double _scale = 1.0;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Grid AppTitleBar;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock ResultText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button SendButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock FileSummary;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ItemsRepeater FileStrip;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private StackPanel SendingPanel;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock SendingText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ListView DeviceList;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private StackPanel StatusPanel;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ProgressRing LoadingRing;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock StatusText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button CloseButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ISendPopupWindow_Bindings Bindings;

	public static void ShowFiles(string[] files)
	{
		if (files == null || files.Length == 0)
		{
			return;
		}
		if (_instance == null)
		{
			_instance = new SendPopupWindow();
			_instance.Closed += delegate
			{
				_instance = null;
			};
		}
		// 每次都是「新的一单」：先把上一单的文件清干净再放进去。
		// 以前这里是纯追加（AddFiles 里有 Contains 去重，但只对同一批有效），
		// 窗口又是单例复用的，于是拖 4 个 → 再拖 4 个就变成 8 个、
		// 12 个……列表越堆越长，最后发出去的是历史文件的合集。
		_instance.ResetFiles();
		_instance.AddFiles(files);
		_instance.ShowAndFocus();
		// 窗口是复用的（_instance 一直挂着），不能只在构造函数里扫一次设备：
		// 否则第二次右键时列表还是几分钟前那几台，和主页面显示的在线设备对不上。
		_instance.ReloadDevices();
	}

	/// <summary>清空本单已选文件，让下一次投递从零开始。</summary>
	private void ResetFiles()
	{
		_files.Clear();
		UpdateFileSummary();
		UpdateButtons();
	}

	public SendPopupWindow()
	{
		InitializeComponent();
		MainWindow.Log("弹窗构造开始");
		base.Title = "发送到华为设备";
		try
		{
			base.SystemBackdrop = new MicaBackdrop();
		}
		catch
		{
		}
		try
		{
			if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
			{
				overlappedPresenter.IsResizable = false;
				overlappedPresenter.IsMaximizable = false;
				overlappedPresenter.IsMinimizable = false;
				overlappedPresenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
			}
			base.ExtendsContentIntoTitleBar = true;
			SetTitleBar(AppTitleBar);
			nint windowHandle = WindowNative.GetWindowHandle(this);
			_scale = Win32Window.ScaleFor(windowHandle);
			ApplySize(2);
			CenterOnScreen();
			Win32Window.ApplyRoundedCorners(windowHandle);
			Win32Window.ClearSystemBorder(windowHandle, Ui.IsDark());
			Win32Window.TrimTopLine(windowHandle);
			if (base.Content is FrameworkElement themeRoot)
			{
				themeRoot.RequestedTheme = (Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light);
			}
			base.AppWindow.IsShownInSwitchers = false;
		}
		catch
		{
		}
		(base.Content as FrameworkElement).Loaded += delegate
		{
			ApplySize(2);
			CenterOnScreen();
		};
		DeviceList.ItemsSource = _devices;
		LoadDevicesAsync();
		StartLiveTimer();
	}

	/// <summary>
	/// 窗口开着的时候每 2 秒跟引擎的实时设备表对齐一次。
	/// 只在这个弹窗可见时跑，关掉就停，不会在后台空转。
	/// 设备签名没变就直接返回，不重建列表、不闪。
	/// </summary>
	private void StartLiveTimer()
	{
		try
		{
			Microsoft.UI.Dispatching.DispatcherQueueTimer timer = base.DispatcherQueue.CreateTimer();
			timer.Interval = TimeSpan.FromSeconds(2.0);
			timer.Tick += delegate
			{
				try
				{
					if (!base.AppWindow.IsVisible)
					{
						return;
					}
					List<DeviceInfo>? live = DeviceService.TryReadLiveDevices();
					// null = 读取失败，保持现状；空列表是正常结果（对方下线）。
					if (live == null)
					{
						return;
					}
					string sig = HuaweiShare.Views.SendPage.DeviceSignature(live);
					if (sig == _liveSig)
					{
						return;
					}
					_liveSig = sig;
					_devices.Clear();
					foreach (DeviceInfo item in live.OrderByDescending((DeviceInfo d) => d.IsFavorite))
					{
						_devices.Add(item);
					}
					if (live.Count == 0)
					{
						StatusPanel.Visibility = Visibility.Visible;
						StatusText.Text = "没找到设备。\n请确认手机已打开「华为分享」，与本机在同一 Wi-Fi";
					}
					else
					{
						StatusPanel.Visibility = Visibility.Collapsed;
						DeviceList.SelectedIndex = 0;
					}
					ApplySize(live.Count);
					UpdateButtons();
				}
				catch
				{
				}
			};
			timer.Start();
		}
		catch
		{
		}
	}

	private string _liveSig = "";

	private void CenterOnScreen()
	{
		try
		{
			RectInt32 workArea = DisplayArea.GetFromWindowId(base.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
			SizeInt32 size = base.AppWindow.Size;
			base.AppWindow.Move(new PointInt32(workArea.X + (workArea.Width - size.Width) / 2, workArea.Y + (workArea.Height - size.Height) / 2));
		}
		catch
		{
		}
	}

	private void ApplySize(int visibleRows)
	{
		try
		{
			double num = (base.Content?.XamlRoot?.RasterizationScale).GetValueOrDefault();
			if (num <= 0.0)
			{
				num = Win32Window.ScaleFor(WindowNative.GetWindowHandle(this));
			}
			if (num <= 0.0)
			{
				num = 1.0;
			}
			_scale = num;
			int num2 = Math.Clamp(visibleRows, 1, 6);
			int num3 = 190 + num2 * 52;
			base.AppWindow.Resize(new SizeInt32((int)Math.Round(400.0 * num), (int)Math.Round((double)num3 * num)));
		}
		catch
		{
		}
	}

	public void ShowAndFocus()
	{
		try
		{
			MainWindow.Log("ShowAndFocus 进入");
			base.AppWindow.Show();
			Activate();
			base.AppWindow.MoveInZOrderAtTop();
			MainWindow.Log("ShowAndFocus 完成");
		}
		catch (Exception ex)
		{
			MainWindow.Log("ShowAndFocus 异常: " + ex);
		}
	}

	/// <summary>窗口复用时重新拉一次设备，保证和主页面看到的是同一份在线列表。</summary>
	public void ReloadDevices()
	{
		try
		{
			LoadDevicesAsync();
		}
		catch (Exception ex)
		{
			MainWindow.Log("ReloadDevices 异常: " + ex.Message);
		}
	}

	private void AddFiles(IEnumerable<string> files)
	{
		foreach (string file in files)
		{
			if (!_files.Contains(file))
			{
				_files.Add(file);
			}
		}
		UpdateFileSummary();
		UpdateButtons();
	}

	private void UpdateFileSummary()
	{
		if (_files.Count == 0)
		{
			FileSummary.Text = "已选择 0 项";
			return;
		}
		ulong num = 0uL;
		int num2 = 0;
		foreach (string file in _files)
		{
			try
			{
				if (Directory.Exists(file))
				{
					num2++;
				}
				else if (File.Exists(file))
				{
					num += (ulong)new FileInfo(file).Length;
				}
			}
			catch
			{
			}
		}
		int num3 = _files.Count - num2;
		List<string> list = new List<string>();
		if (num3 > 0)
		{
			list.Add($"{num3} 个文件");
		}
		if (num2 > 0)
		{
			list.Add($"{num2} 个文件夹");
		}
		FileSummary.Text = ((list.Count == 0) ? $"已选择 {_files.Count} 项" : $"已选择 {_files.Count} 项 · {string.Join(" · ", list)} · {SendProgress.HumanSize(num)}");
	}

	private async Task LoadDevicesAsync()
	{
		LoadingRing.IsActive = true;
		StatusPanel.Visibility = Visibility.Visible;
		StatusText.Text = "正在查找附近设备…";
		// 先直接读引擎的实时设备表（主页面显示的也是这份），
		// 有就直接用，避免每次弹窗都触发一次 5 秒的主动扫描、看起来比主页慢半拍。
		// 注意这里不能用会回落到历史日志的重载：日志里留的是开机以来所有发现过的设备，
		// 会跟主页/右键菜单显示的在线列表对不上。
		List<DeviceInfo> list = DeviceService.ReadLiveDevices();
		if (list.Count == 0)
		{
			list = await DeviceService.ScanNowAsync(5);
		}
		if (list.Count == 0 && Environment.GetEnvironmentVariable("HWS_DEMO") == "1")
		{
			string ip = EngineApi.ReadString(EngineApi.hse_local_address()) ?? "127.0.0.1";
			list = new List<DeviceInfo>
			{
				new DeviceInfo
				{
					Name = "本机回环",
					Ip = ip,
					Port = 5684,
					Kind = DeviceKind.Phone,
					IsOnline = true
				}
			};
		}
		_devices.Clear();
		foreach (DeviceInfo item in list.OrderByDescending((DeviceInfo d) => d.IsFavorite))
		{
			_devices.Add(item);
		}
		_liveSig = HuaweiShare.Views.SendPage.DeviceSignature(list);
		LoadingRing.IsActive = false;
		if (list.Count == 0)
		{
			StatusPanel.Visibility = Visibility.Visible;
			StatusText.Text = "没找到设备。\n请确认手机已打开「华为分享」，与本机在同一 Wi-Fi";
		}
		else
		{
			StatusPanel.Visibility = Visibility.Collapsed;
			DeviceList.SelectedIndex = 0;
		}
		ApplySize((list.Count == 0) ? 1 : list.Count);
		CenterOnScreen();
		UpdateButtons();
	}

	private void DeviceList_SelectionChanged(object sender, SelectionChangedEventArgs e)
	{
		UpdateButtons();
	}

	private void UpdateButtons()
	{
		bool isEnabled = _files.Count > 0 && DeviceList.SelectedItem is DeviceInfo && _sendCts == null;
		SendButton.IsEnabled = isEnabled;
	}

	private async void SendButton_Click(object sender, RoutedEventArgs e)
	{
		object selectedItem = DeviceList.SelectedItem;
		if (!(selectedItem is DeviceInfo target) || _files.Count == 0)
		{
			return;
		}
		_sendCts = new CancellationTokenSource();
		_sendCts.Token.Register(delegate
		{
		});
		SendingPanel.Visibility = Visibility.Visible;
		ResultText.Text = "";
		SendButton.IsEnabled = false;
		TransferCardWindow card = new TransferCardWindow(target.Name);
		card.ShowCard();
		ulong totalBytes = 0uL;
		foreach (string file in _files)
		{
			try
			{
				if (File.Exists(file))
				{
					totalBytes += (ulong)new FileInfo(file).Length;
				}
				else if (Directory.Exists(file))
				{
					totalBytes += (ulong)DirSize(file);
				}
			}
			catch
			{
			}
		}
		Progress<SendProgress> progress = new Progress<SendProgress>(delegate(SendProgress p)
		{
			SendingText.Text = (string.IsNullOrEmpty(p.SizeText) ? p.Message : (p.SizeText + "  " + p.SpeedText));
			if (p.Phase == TransferPhase.Running)
			{
				string detail = (string.IsNullOrEmpty(p.SizeText) ? p.SpeedText : (p.SizeText + "  " + p.SpeedText));
				card.UpdateProgress(p.Percent, detail);
			}
			else
			{
				TransferPhase phase = p.Phase;
				if (phase == TransferPhase.Done || phase == TransferPhase.Failed)
				{
					ResultText.Text = p.Message;
				}
			}
		});
		SendResult sendResult = await SendService.SendAsync(target, _files.ToList(), progress, _sendCts.Token);
		_sendCts = null;
		SendingPanel.Visibility = Visibility.Collapsed;
		SendButton.IsEnabled = true;
		if (sendResult.Success)
		{
			ResultText.Text = "已发送到 " + target.Name;
			card.ShowDone(SendProgress.HumanSize(totalBytes));
		}
		else
		{
			ResultText.Text = sendResult.Message;
			card.ShowFailed(sendResult.Message);
		}
	}

	private static long DirSize(string path)
	{
		try
		{
			return new DirectoryInfo(path).EnumerateFiles("*", SearchOption.AllDirectories).Sum((FileInfo f) => f.Length);
		}
		catch
		{
			return 0L;
		}
	}

	private void CancelButton_Click(object sender, RoutedEventArgs e)
	{
		if (_sendCts != null)
		{
			_sendCts.Cancel();
			SendService.Cancel();
			return;
		}
		try
		{
			base.AppWindow.Hide();
		}
		catch
		{
		}
	}

	private void CloseButton_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			base.AppWindow.Hide();
		}
		catch
		{
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("ms-appx:///SendPopupWindow.xaml");
			Application.LoadComponent(this, resourceLocator, ComponentResourceLocation.Application);
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void Connect(int connectionId, object target)
	{
		switch (connectionId)
		{
		case 2:
			AppTitleBar = target.As<Grid>();
			break;
		case 3:
			ResultText = target.As<TextBlock>();
			break;
		case 4:
			target.As<Button>().Click += CancelButton_Click;
			break;
		case 5:
			SendButton = target.As<Button>();
			SendButton.Click += SendButton_Click;
			break;
		case 6:
			FileSummary = target.As<TextBlock>();
			break;
		case 7:
			FileStrip = target.As<ItemsRepeater>();
			break;
		case 8:
			SendingPanel = target.As<StackPanel>();
			break;
		case 9:
			SendingText = target.As<TextBlock>();
			break;
		case 10:
			DeviceList = target.As<ListView>();
			DeviceList.SelectionChanged += DeviceList_SelectionChanged;
			break;
		case 11:
			StatusPanel = target.As<StackPanel>();
			break;
		case 12:
			LoadingRing = target.As<ProgressRing>();
			break;
		case 13:
			StatusText = target.As<TextBlock>();
			break;
		case 19:
			CloseButton = target.As<Button>();
			CloseButton.Click += CloseButton_Click;
			break;
		}
		_contentLoaded = true;
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public IComponentConnector GetBindingConnector(int connectionId, object target)
	{
		IComponentConnector result = null;
		if (connectionId == 15)
		{
			Grid grid = (Grid)target;
			SendPopupWindow_obj15_Bindings sendPopupWindow_obj15_Bindings = new SendPopupWindow_obj15_Bindings();
			result = sendPopupWindow_obj15_Bindings;
			sendPopupWindow_obj15_Bindings.SetDataRoot(grid.DataContext);
			grid.DataContextChanged += sendPopupWindow_obj15_Bindings.DataContextChangedHandler;
			DataTemplate.SetExtensionInstance(grid, sendPopupWindow_obj15_Bindings);
			XamlBindingHelper.SetDataTemplateComponent(grid, sendPopupWindow_obj15_Bindings);
		}
		return result;
	}
}




