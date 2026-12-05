using System;
using System.Collections.Generic;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HuaweiShare.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using WinRT;
using WinRT.HuaweiShareVtableClasses;
using WinRT.Interop;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace HuaweiShare.Views;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
[WinRTExposedType(typeof(HuaweiShare_Views_ReceivePageWinRTTypeDetails))]
public sealed class SendPage : Page, IComponentConnector
{
	private readonly List<PendingFile> _files = new List<PendingFile>();

	private readonly List<DeviceInfo> _devices = new List<DeviceInfo>();

	private DeviceInfo? _target;

	private CancellationTokenSource? _sendCts;

	private TextBlock? _hotspotState;

	private TextBlock? _hotspotHint;

	private TextBlock? _hotspotInfo;

	private Button? _hotspotButton;

	private bool _hotspotBusy;

	private TextBlock _heroStatusText = null!;

	private Border _heroStatusPill = null!;

	private TextBlock _recvSwitchText = null!;

	private ToggleSwitch _recvSwitch = null!;

	private ToggleSwitch _autoSwitch = null!;

	private TextBlock _destText = null!;

	private StackPanel _devicePanel = null!;

	private TextBlock _deviceStatus = null!;

	private StackPanel _discoveredPanel = null!;

	private StackPanel _recvProgressPanel = null!;

	private ProgressBar _recvProgressBar = null!;

	private TextBlock _recvProgressText = null!;

	private Button _unbindButton = null!;

	private Button _scanButton = null!;

	private ProgressRing _scanRing = null!;

	private TextBlock _boundTitle = null!;

	private TextBlock _boundSub = null!;

	private TextBlock _boundState = null!;

	private Button _bindButton = null!;

	private StackPanel _filePanel = null!;

	private TextBlock _fileSummary = null!;

	private Button _clearButton = null!;

	private Border _dropZone = null!;

	private TextBlock _dropText = null!;

	private FontIcon _dropIcon = null!;

	private Button _sendButton = null!;

	private Button _cancelButton = null!;

	private Grid _progressPanel = null!;

	private ProgressBar _progressBar = null!;

	private TextBlock _progressText = null!;

	private TextBlock _resultText = null!;

	private StackPanel _historyPanel = null!;

	private TextBlock _historyStats = null!;

	private TextBox _nameBox = null!;

	private Button _nameSaveButton = null!;

	private ToggleSwitch _floatSwitch = null!;

	private TextBlock _menuText = null!;

	private bool _built;

	private bool _sync;

	private DispatcherTimer? _tick;

	public SendPage()
	{
		BuildUi();
		RefreshTargetCard();
		RefreshFiles();
		RefreshReceiver();
		RefreshHistory();
		RefreshSettings();
		RefreshHotspot();
		StartTicker();
		_ = ScanAsync();
	}

	private void StartTicker()
	{
		_tick = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(0.5)
		};
		_tick.Tick += delegate
		{
			RefreshReceiver();
			RefreshHotspot();
			// 每 2 秒把「发现的设备」跟引擎实时表对齐。
			// 以前这个列表只在启动和手动点「扫描」时更新，开着一天也不会变，
			// 右键菜单/弹窗显示的却是实时表，两边就对不上了。
			if (++_tickCount % 4 == 0)
			{
				RefreshDevicesLive();
			}
		};
		_tick.Start();
	}

	private int _tickCount;

	private string _deviceSig = "";

	/// <summary>
	/// 把本页设备列表同步成引擎的实时表（主页面、右键菜单、弹窗共用这一份）。
	/// 只在名字/地址签名变化时才重建 UI，避免每 2 秒闪一次。
	/// </summary>
	private void RefreshDevicesLive()
	{
		try
		{
			// 正在主动扫描时不插手，让 ScanAsync 自己走完。
			if (_scanRing != null && _scanRing.IsActive)
			{
				return;
			}
			List<DeviceInfo>? live = DeviceService.TryReadLiveDevices();
			// null = 引擎还没起来/读取失败，保持现状，别把界面清空。
			// 空列表 ≠ 失败：对方关掉华为分享、关 Wi-Fi，实时表本来就该是空。
			if (live == null)
			{
				return;
			}
			string sig = DeviceSignature(live);
			if (sig == _deviceSig)
			{
				return;
			}
			_deviceSig = sig;
			_devices.Clear();
			_devices.AddRange(live.OrderByDescending((DeviceInfo d) => d.Name));
			if (_deviceStatus != null)
			{
				_deviceStatus.Text = ((live.Count == 0) ? "没发现设备" : $"发现 {live.Count} 台设备");
			}
			RebuildDevicePanel();
			RefreshTargetCard();
			UpdateSendButton();
		}
		catch
		{
		}
	}

	internal static string DeviceSignature(IEnumerable<DeviceInfo> devices)
	{
		System.Text.StringBuilder sb = new System.Text.StringBuilder();
		foreach (DeviceInfo d in devices)
		{
			sb.Append(d.Name).Append('@').Append(d.Address).Append(';');
		}
		return sb.ToString();
	}

	/// <summary>外部（右键菜单点名设备）改了接收方，主页面跟着重画一遍。</summary>
	public void OnTargetChangedExternally()
	{
		try
		{
			RefreshTargetCard();
			RebuildDevicePanel();
			UpdateSendButton();
		}
		catch
		{
		}
	}

	/// <summary>菜单「文件 → 选择要发送的文件…」。</summary>
	public void PickFilesFromMenu()
	{
		PickButton_Click(this, new RoutedEventArgs());
	}

	/// <summary>菜单「设备 → 重新扫描」。</summary>
	public void ScanFromMenu()
	{
		_ = ScanAsync();
	}

	/// <summary>菜单「设备 → 清除已选接收方」。</summary>
	public void ClearTargetFromMenu()
	{
		ClearTarget();
	}

	/// <summary>系统主题变了就重建界面（代码构建的界面不会自动换色）。</summary>
	public void RebuildForTheme()
	{
		try
		{
			_built = false;
			BuildUi();
			RefreshTargetCard();
			RefreshFiles();
			RefreshReceiver();
			RefreshHistory();
			RefreshSettings();
			RefreshHotspot();
		}
		catch
		{
		}
	}

	private void BuildUi()
	{
		bool dark = Ui.IsDark();
		base.Background = Ui.PageGradient(dark);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 12.0,
			// 24px 外边距是 Windows 设置页的标准留白；14/16 的卡片内边距也是。
			Padding = new Thickness(Ui.PagePad, 12.0, Ui.PagePad, Ui.PagePad)
		};
		stackPanel.Children.Add(BuildHero());
		Grid grid = Ui.TwoColumn(1.1, 1.0);
		Border sendCard = BuildSendCard();
		Grid.SetColumn(sendCard, 0);
		grid.Children.Add(sendCard);
		Border receiveCard = BuildReceiveCard();
		Grid.SetColumn(receiveCard, 1);
		grid.Children.Add(receiveCard);
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(BuildHistoryCard());
		ScrollViewer scrollViewer = new ScrollViewer
		{
			Content = stackPanel,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			VerticalAlignment = VerticalAlignment.Stretch
		};
		base.Content = scrollViewer;
		_built = true;
	}

	private UIElement BuildHero()
	{
		StackPanel left = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 14.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		Border logo = Ui.Badge("\ue72d", 36.0, 18.0);
		logo.CornerRadius = new CornerRadius(Ui.RadiusSmall);
		left.Children.Add(logo);
		StackPanel titles = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		titles.Children.Add(Ui.Txt("HuaweiShare", 20.0, bold: true));
		titles.Children.Add(Ui.Txt("华为手机 ⇄ 这台电脑 · 同一局域网直传", 12.5, bold: false, Ui.Secondary()));
		left.Children.Add(titles);
		StackPanel right = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		_heroStatusPill = Ui.StatusPill("未运行", out _heroStatusText);
		right.Children.Add(_heroStatusPill);
		Grid grid = new Grid();
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.Children.Add(left);
		Grid.SetColumn(right, 1);
		grid.Children.Add(right);
		// 页面标题直接铺在页面上，不再套一层卡片 —— Windows 设置页的标题区就是这样，
		// 套卡片会看起来像网页上的面板，和系统格格不入。
		return new Border
		{
			Background = null,
			Padding = new Thickness(0.0, 4.0, 0.0, 6.0),
			Child = grid
		};
	}

	private Border BuildSendCard()
	{
		Border card = Ui.Card("发送到手机", "选好文件，点一下设备就发过去", "\ue898", out StackPanel body);
		Grid grid = new Grid
		{
			Background = Ui.Layer(),
			Padding = new Thickness(12.0, 10.0, 12.0, 10.0),
			ColumnSpacing = 10.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 2.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		_boundTitle = Ui.Txt("未选择设备", 13.5, bold: true);
		_boundSub = Ui.Txt("选好文件后，点下面任意一台设备就发过去", 11.5, bold: false, Ui.Secondary());
		stackPanel.Children.Add(_boundTitle);
		stackPanel.Children.Add(_boundSub);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(new Border
		{
			Width = 34.0,
			Height = 34.0,
			CornerRadius = new CornerRadius(Ui.Radius),
			Background = Ui.Stroke(),
			VerticalAlignment = VerticalAlignment.Center,
			Child = Ui.Icon("\ue8ea", 16.0)
		});
		grid.Children.Add(stackPanel);
		StackPanel statePanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		_boundState = Ui.Txt("", 11.5, bold: true, Ui.Secondary());
		_boundState.VerticalAlignment = VerticalAlignment.Center;
		statePanel.Children.Add(_boundState);
		_unbindButton = MakeButton("取消选择", "\ue711", 0);
		_unbindButton.Visibility = Visibility.Collapsed;
		_unbindButton.Click += delegate
		{
			ClearTarget();
		};
		statePanel.Children.Add(_unbindButton);
		Grid.SetColumn(statePanel, 2);
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.Children.Add(statePanel);
		body.Children.Add(grid);
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 6.0
		};
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		Button bindButton = MakeButton("选择设备", "\ue772", 0);
		bindButton.Click += delegate
		{
			ShowDevicePicker();
		};
		_bindButton = bindButton;
		Button pickButton = MakeButton("选文件", "\ue8e5", 1);
		pickButton.Click += PickButton_Click;
		Button clearButton = MakeButton("清空", "\ue74d", 0);
		clearButton.Click += delegate
		{
			if (_sendCts == null)
			{
				_files.Clear();
				RefreshFiles();
			}
		};
		_clearButton = clearButton;
		_scanRing = new ProgressRing
		{
			Width = 12.0,
			Height = 12.0,
			IsActive = false,
			VerticalAlignment = VerticalAlignment.Center
		};
		_scanButton = MakeButton("扫描", "\ue72c", 0);
		_scanButton.VerticalAlignment = VerticalAlignment.Center;
		_scanButton.Click += async delegate
		{
			await ScanAsync();
		};
		stackPanel3.Children.Add(bindButton);
		stackPanel3.Children.Add(pickButton);
		stackPanel3.Children.Add(clearButton);
		stackPanel3.Children.Add(_scanButton);
		stackPanel3.Children.Add(_scanRing);
		_fileSummary = Ui.Txt("尚未选择文件", 11.5, bold: false, Ui.Secondary());
		_fileSummary.VerticalAlignment = VerticalAlignment.Center;
		StackPanel stackPanel4 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0,
			HorizontalAlignment = HorizontalAlignment.Right
		};
		stackPanel4.Children.Add(_fileSummary);
		Grid.SetColumn(stackPanel4, 1);
		Grid grid2 = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid2.Children.Add(stackPanel3);
		grid2.Children.Add(stackPanel4);
		stackPanel2.Children.Add(grid2);
		_dropZone = new Border
		{
			BorderBrush = Ui.Stroke(),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(Ui.Radius),
			Padding = new Thickness(12.0, 3.0, 12.0, 3.0),
			Background = Ui.Layer(),
			Visibility = Visibility.Collapsed
		};
		stackPanel2.Children.Add(_dropZone);
		_filePanel = new StackPanel
		{
			Spacing = 4.0
		};
		ScrollViewer scrollViewer = new ScrollViewer
		{
			Content = _filePanel,
			MaxHeight = 168.0,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		};
		stackPanel2.Children.Add(scrollViewer);
		body.Children.Add(stackPanel2);
		_devicePanel = new StackPanel
		{
			Spacing = 6.0,
			Visibility = Visibility.Visible
		};
		body.Children.Add(_devicePanel);
		_progressPanel = new Grid
		{
			Visibility = Visibility.Collapsed,
			RowSpacing = 4.0
		};
		_progressPanel.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		_progressPanel.RowDefinitions.Add(new RowDefinition
		{
			Height = GridLength.Auto
		});
		_progressBar = new ProgressBar
		{
			Value = 0.0,
			HorizontalAlignment = HorizontalAlignment.Stretch
		};
		_progressText = Ui.Txt("", 11.5, bold: false, Ui.Secondary());
		Grid.SetRow(_progressText, 1);
		_progressPanel.Children.Add(_progressBar);
		_progressPanel.Children.Add(_progressText);
		body.Children.Add(_progressPanel);
		_resultText = Ui.Txt("", 11.5, bold: false, Ui.Secondary());
		body.Children.Add(_resultText);
		_sendButton = new Button
		{
			Content = BuildSendContent("发送"),
			HorizontalAlignment = HorizontalAlignment.Stretch,
			HorizontalContentAlignment = HorizontalAlignment.Center,
			Padding = new Thickness(16.0, 10.0, 16.0, 10.0),
			CornerRadius = new CornerRadius(Ui.Radius),
			IsEnabled = false
		};
		_sendButton.Click += SendButton_Click;
		_cancelButton = new Button
		{
			Content = "取消",
			HorizontalAlignment = HorizontalAlignment.Stretch,
			CornerRadius = new CornerRadius(Ui.Radius),
			Visibility = Visibility.Collapsed
		};
		_cancelButton.Click += CancelButton_Click;
		Grid grid3 = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid3.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid3.Children.Add(_sendButton);
		Grid.SetColumn(_cancelButton, 1);
		grid3.Children.Add(_cancelButton);
		body.Children.Add(grid3);
		return card;
	}

	private static StackPanel BuildSendContent(string text)
	{
		return new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			Children =
			{
				Ui.Icon("\ue724", 14.0),
				Ui.Txt(text, 13.0, bold: true)
			}
		};
	}

	private Border BuildReceiveCard()
	{
		Border card = Ui.Card("接收", "手机发过来的文件自动存到收件目录", "\ue896", out StackPanel body);
		/* 首次连不上，九成是手机端「华为分享」的可见范围还停在「仅联系人」。
		   鸿蒙/EMUI 默认就是这个值，电脑扫不到手机、手机也发不过来，
		   而用户在两端界面上都看不到任何「被拒绝」的提示，只会觉得「这东西坏了」。
		   所以这条说明必须放在接收卡片最上面——它是排查的第一步，不是附注。 */
		TextBlock visibilityTip = Ui.Txt(
			"第一次用，先在手机「华为分享」里把可见范围设成「所有人可见」，"
			+ "否则电脑扫不到手机；连上一次之后就一直能用了。", 11.5, bold: false, Ui.Secondary());
		visibilityTip.TextWrapping = TextWrapping.Wrap;
		body.Children.Add(visibilityTip);
		_recvSwitch = new ToggleSwitch
		{
			OnContent = "正在接收",
			OffContent = "已停止",
			IsOn = true
		};
		_recvSwitch.Toggled += RecvSwitch_Toggled;
		body.Children.Add(_recvSwitch);
		_autoSwitch = new ToggleSwitch
		{
			OnContent = "自动接收（不弹确认框）",
			OffContent = "收到文件先问我"
		};
		_autoSwitch.Toggled += AutoSwitch_Toggled;
		body.Children.Add(_autoSwitch);
		Grid grid = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 2.0
		};
		stackPanel.Children.Add(Ui.Txt("收件目录", 12.0, bold: true));
		_destText = Ui.Ellipsis("", 11.5, Ui.Secondary());
		stackPanel.Children.Add(_destText);
		grid.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		Button button = MakeButton("打开", "\ue838", 0);
		button.Click += delegate
		{
			OpenDest();
		};
		Button button2 = MakeButton("更改", "\ue8b7", 0);
		button2.Click += async delegate
		{
			await PickDestAsync();
		};
		stackPanel2.Children.Add(button);
		stackPanel2.Children.Add(button2);
		Grid.SetColumn(stackPanel2, 1);
		grid.Children.Add(stackPanel2);
		body.Children.Add(grid);
		_deviceStatus = Ui.Txt("", 11.0, bold: false, Ui.Secondary());
		_deviceStatus.Visibility = Visibility.Collapsed;
		_recvProgressPanel = new StackPanel
		{
			Spacing = 3.0,
			Visibility = Visibility.Collapsed
		};
		_recvProgressBar = new ProgressBar
		{
			Value = 0.0,
			HorizontalAlignment = HorizontalAlignment.Stretch
		};
		_recvProgressText = Ui.Ellipsis("", 11.0, Ui.Secondary());
		_recvProgressPanel.Children.Add(_recvProgressText);
		_recvProgressPanel.Children.Add(_recvProgressBar);
		body.Children.Add(_recvProgressPanel);
		body.Children.Add(new Border
		{
			Height = 1.0,
			Background = Ui.Stroke(),
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		});
		body.Children.Add(BuildHotspotSection());
		return card;
	}

	/// <summary>
	/// 没有路由器时的兜底：本机开热点，手机连上来就能收发。
	/// </summary>
	private StackPanel BuildHotspotSection()
	{
		StackPanel panel = new StackPanel
		{
			Spacing = 6.0
		};
		StackPanel head = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		head.Children.Add(Ui.Txt("没网也能传 · 本机热点", 12.0, bold: true));
		_hotspotState = Ui.Txt("", 11.0, bold: false, Ui.Secondary());
		_hotspotState.VerticalAlignment = VerticalAlignment.Center;
		head.Children.Add(_hotspotState);
		panel.Children.Add(head);
		_hotspotHint = Ui.Txt("打开后手机连上这台电脑发出的 Wi-Fi，就能正常收发（不需要互联网）", 10.5, bold: false, Ui.Secondary());
		_hotspotHint.TextWrapping = TextWrapping.Wrap;
		panel.Children.Add(_hotspotHint);
		StackPanel row = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		_hotspotButton = MakeButton("开启热点", "\ue704", 0);
		_hotspotButton.Click += async delegate
		{
			await ToggleHotspotAsync();
		};
		row.Children.Add(_hotspotButton);
		_hotspotInfo = Ui.Ellipsis("", 10.5, Ui.Secondary());
		_hotspotInfo.VerticalAlignment = VerticalAlignment.Center;
		row.Children.Add(_hotspotInfo);
		panel.Children.Add(row);
		return panel;
	}

	private async Task ToggleHotspotAsync()
	{
		if (_hotspotBusy)
		{
			return;
		}
		_hotspotBusy = true;
		try
		{
			_hotspotButton.IsEnabled = false;
			_hotspotState.Text = "处理中…";
			HotspotService.State state = HotspotService.Snapshot();
			if (state.Running)
			{
				string? err = await HotspotService.StopAsync();
				if (err != null)
				{
					ToastWindow.Push("关闭热点失败", err, isError: true);
				}
				else
				{
					ToastWindow.Push("热点已关闭", "手机下次要传东西时再打开就行");
				}
			}
			else
			{
				string? err2 = await HotspotService.StartAsync(AppSettings.Current.EffectiveHotspotSsid, AppSettings.Current.EffectiveHotspotPassphrase);
				if (err2 != null)
				{
					ToastWindow.Push("开启热点失败", err2, isError: true);
				}
				else
				{
					// 新网卡出现后引擎需要重新广播，才把 192.168.137.x 纳入发现。
					AppSettings.Current.HotspotSsid = string.IsNullOrEmpty(AppSettings.Current.HotspotSsid) ? HotspotService.Snapshot().Ssid : AppSettings.Current.HotspotSsid;
					AppSettings.Current.HotspotPassphrase = string.IsNullOrEmpty(AppSettings.Current.HotspotPassphrase) ? HotspotService.Snapshot().Passphrase : AppSettings.Current.HotspotPassphrase;
					AppSettings.Current.Save();
					await Task.Delay(1200);
					try
					{
						if (ReceiverService.IsRunning)
						{
							await ReceiverService.RestartAsync(AppSettings.Current.EffectiveReceiveDir, AppSettings.Current.EffectiveDeviceName, ReceiverService.DefaultPort);
						}
					}
					catch (Exception ex)
					{
						HuaweiShare.MainWindow.Log("热点开启后重启接收失败: " + ex.Message);
					}
					HotspotService.State now = HotspotService.Snapshot();
					ToastWindow.Push("热点已开启", $"手机连 Wi-Fi「{now.Ssid}」，密码 {now.Passphrase}");
				}
			}
		}
		catch (Exception ex2)
		{
			ToastWindow.Push("热点操作失败", ex2.Message, isError: true);
		}
		finally
		{
			_hotspotBusy = false;
			_hotspotButton.IsEnabled = true;
			RefreshHotspot();
		}
	}

	private void RefreshHotspot()
	{
		if (!_built || _hotspotButton == null || _hotspotState == null)
		{
			return;
		}
		try
		{
			HotspotService.State state = HotspotService.Snapshot();
			if (!state.Supported)
			{
				_hotspotState.Text = "不可用";
				_hotspotButton.Content = "开启热点";
				_hotspotButton.IsEnabled = false;
				_hotspotInfo.Text = state.Message;
				return;
			}
			_hotspotButton.IsEnabled = true;
			if (state.Running)
			{
				_hotspotState.Text = "已开启";
				_hotspotButton.Content = "关闭热点";
				_hotspotInfo.Text = $"Wi-Fi「{state.Ssid}」· 密码 {state.Passphrase}";
			}
			else
			{
				_hotspotState.Text = "";
				_hotspotButton.Content = "开启热点";
				string? address = HotspotService.HotspotAddress();
				_hotspotInfo.Text = HotspotService.HasUsableLan() ? "当前已有局域网，也可以直接开热点给手机连" : "当前没有可用网络，建议开热点";
				if (address != null)
				{
					_hotspotInfo.Text = address;
				}
			}
		}
		catch
		{
		}
	}

	private Border BuildHistoryCard()
	{
		Border card = Ui.Card("传输记录", "最近的成功 / 失败明细", "\ue81c", out StackPanel body);
		_historyStats = Ui.Txt("", 12.0, bold: true);
		body.Children.Add(_historyStats);
		_historyPanel = new StackPanel
		{
			Spacing = 2.0
		};
		ScrollViewer list = new ScrollViewer
		{
			Content = _historyPanel,
			Height = 166.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			VerticalScrollMode = ScrollMode.Auto,
			Padding = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		body.Children.Add(list);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 6.0
		};
		Button button = MakeButton("查看运行日志", "\ue9d9", 0);
		button.Click += delegate
		{
			_ = Dialogs.ShowLogAsync();
		};
		Button button2 = MakeButton("刷新", "\ue72c", 0);
		button2.Click += delegate
		{
			RefreshHistory();
		};
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(button2);
		body.Children.Add(stackPanel);
		return card;
	}

	private Border BuildSettingsCard()
	{
		Border card = Ui.Card("设置", "设备名、悬浮窗与系统集成", out StackPanel body);
		Grid grid = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 3.0
		};
		stackPanel.Children.Add(Ui.Txt("本机在手机上显示的名字", 12.0, bold: true));
		_nameBox = new TextBox
		{
			PlaceholderText = "留空则使用 Windows 计算机名"
		};
		stackPanel.Children.Add(_nameBox);
		grid.Children.Add(stackPanel);
		Button button = MakeButton("保存并重启接收", "\ue74e", 1);
		button.VerticalAlignment = VerticalAlignment.Bottom;
		button.Click += SaveName_Click;
		_nameSaveButton = button;
		Grid.SetColumn(button, 1);
		grid.Children.Add(button);
		body.Children.Add(grid);
		body.Children.Add(new Border
		{
			Height = 1.0,
			Background = Ui.Stroke()
		});
		_floatSwitch = new ToggleSwitch
		{
			OnContent = "显示悬浮窗（把文件拖进去直接发给绑定设备）",
			OffContent = "不显示悬浮窗"
		};
		_floatSwitch.Toggled += FloatSwitch_Toggled;
		body.Children.Add(_floatSwitch);
		Grid grid2 = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid2.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 2.0
		};
		stackPanel2.Children.Add(Ui.Txt("右键菜单（资源管理器）", 12.0, bold: true));
		_menuText = Ui.Txt("", 11.5, bold: false, Ui.Secondary());
		stackPanel2.Children.Add(_menuText);
		grid2.Children.Add(stackPanel2);
		Button button2 = MakeButton("安装 / 修复", "\ue7b8", 0);
		button2.VerticalAlignment = VerticalAlignment.Center;
		button2.Click += delegate
		{
			try
			{
				ContextMenuService.Install();
				RefreshSettings();
				ToastWindow.Push("右键菜单已安装", "在文件上右键即可看到「发送到华为设备」");
			}
			catch (Exception ex)
			{
				ToastWindow.Push("安装失败", ex.Message, isError: true);
			}
		};
		Grid.SetColumn(button2, 1);
		grid2.Children.Add(button2);
		body.Children.Add(grid2);
		body.Children.Add(new Border
		{
			Height = 1.0,
			Background = Ui.Stroke()
		});
		StackPanel stackPanel3 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0
		};
		Button button3 = MakeButton("关于", "\ue946", 0);
		button3.Click += delegate
		{
			App.MainWindowWindow?.ShowAbout();
		};
		stackPanel3.Children.Add(button3);
		body.Children.Add(stackPanel3);
		return card;
	}

	private static Button MakeButton(string text, string glyph, int kind)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		if (!string.IsNullOrEmpty(glyph))
		{
			stackPanel.Children.Add(Ui.Icon(glyph, 14.0));
		}
		// 按钮文字属 Body 档（14），靠它把行高撑到系统的 32px。
		// 之前 12.5 + 6/7 的内边距只有 29-30px，比系统按钮矮一档。
		stackPanel.Children.Add(Ui.Txt(text, 14.0, bold: false));
		Button button = new Button
		{
			Content = stackPanel,
			// 系统 ButtonPadding 就是 11,5,11,6。
			Padding = new Thickness(11.0, 5.0, 11.0, 6.0),
			MinHeight = 32.0,
			// 按钮是「控件小圆角」4，不是卡片的 8。
			CornerRadius = new CornerRadius(Ui.RadiusSmall)
		};
		if (kind == 1)
		{
			if (Application.Current.Resources.TryGetValue("AccentButtonStyle", out object? style) && style is Style s)
			{
				button.Style = s;
			}
		}
		return button;
	}

	private void ShowDevicePicker()
	{
		RebuildDevicePanel();
		_devicePanel.Visibility = Visibility.Visible;
	}

	private void RebuildDevicePanel()
	{
		_devicePanel.Children.Clear();
		if (_discoveredPanel != null)
		{
			_discoveredPanel.Children.Clear();
		}
		if (_devices.Count == 0)
		{
			StackPanel stackPanel = new StackPanel
			{
				Spacing = 2.0
			};
			stackPanel.Children.Add(Ui.Txt("没发现设备", 12.0, bold: true, Ui.Secondary()));
			stackPanel.Children.Add(Ui.Txt("确认手机已开启「华为分享」，并与电脑连在同一个 Wi-Fi，然后点「扫描」。", 11.0, bold: false, Ui.Secondary()));
			_devicePanel.Children.Add(stackPanel);
			return;
		}
		_devicePanel.Children.Add(Ui.Txt($"发现的设备（{_devices.Count}）· 点一下就是这一单的接收方", 11.5, bold: false, Ui.Secondary()));
		foreach (DeviceInfo device in _devices)
		{
			_devicePanel.Children.Add(BuildDeviceRow(device));
		}
	}

	private Border BuildDeviceRow(DeviceInfo device)
	{
		DeviceInfo d = device;
		bool isSelected = _target != null && _target.Address == d.Address;
		Border row = new Border
		{
			Background = (isSelected ? Ui.Accent() : Ui.Card()),
			BorderBrush = Ui.Stroke(),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(Ui.Radius),
			Padding = new Thickness(9.0, 6.0, 9.0, 7.0)
		};
		Grid grid = new Grid
		{
			ColumnSpacing = 8.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		Border icon = new Border
		{
			Width = 26.0,
			Height = 26.0,
			CornerRadius = new CornerRadius(Ui.Radius),
			Background = (isSelected ? Ui.AccentText() : Ui.Stroke()),
			VerticalAlignment = VerticalAlignment.Center,
			Child = Ui.Icon(d.Glyph, 13.0, isSelected ? Ui.Accent() : null)
		};
		grid.Children.Add(icon);
		StackPanel text = new StackPanel
		{
			Spacing = 0.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		text.Children.Add(Ui.Txt(d.Name, 12.0, bold: true, isSelected ? Ui.AccentText() : null));
		text.Children.Add(Ui.Txt(d.Ip + " · " + d.KindText, 10.5, bold: false, isSelected ? Ui.AccentText() : Ui.Secondary()));
		Grid.SetColumn(text, 1);
		grid.Children.Add(text);
		TextBlock state = Ui.Txt(isSelected ? "已选" : "发送", 11.0, bold: true, isSelected ? Ui.AccentText() : Ui.Secondary());
		state.VerticalAlignment = VerticalAlignment.Center;
		Grid.SetColumn(state, 2);
		grid.Children.Add(state);
		row.Child = grid;
		// 支持把文件直接拖到这一行上：光标在哪台设备上，就发给哪台。
		AttachDeviceDrop(row, d);
		row.Tapped += delegate
		{
			// 点一下就选中这一单的接收方，不落盘、不跨重启保留。
			// 有文件就直接发过去，省掉「先选设备再点发送」那一步。
			_target = d;
			RefreshTargetCard();
			RebuildDevicePanel();
			UpdateSendButton();
			if (_files.Count > 0 && _sendCts == null)
			{
				SendButton_Click(this, new RoutedEventArgs());
			}
			else
			{
				ToastWindow.Push("已选择 " + d.Name, "选好文件后点「发送」即可");
			}
		};
		return row;
	}

	/// <summary>把某个元素变成"拖文件到这里就发给指定设备"的投放目标。</summary>
	private void AttachDeviceDrop(UIElement element, DeviceInfo device)
	{
		element.AllowDrop = true;
		element.DragOver += delegate(object sender, DragEventArgs e)
		{
			if (e.DataView.Contains(StandardDataFormats.StorageItems))
			{
				e.AcceptedOperation = DataPackageOperation.Copy;
				e.DragUIOverride.Caption = "发送到 " + device.Name;
				e.DragUIOverride.IsCaptionVisible = true;
				e.DragUIOverride.IsGlyphVisible = true;
				if (sender is Border border)
				{
					border.BorderBrush = Ui.Accent();
					border.BorderThickness = new Thickness(2.0);
				}
			}
			else
			{
				e.AcceptedOperation = DataPackageOperation.None;
			}
		};
		element.DragLeave += delegate(object sender, DragEventArgs e)
		{
			if (sender is Border border)
			{
				border.BorderBrush = Ui.Stroke();
				border.BorderThickness = new Thickness(1.0);
			}
		};
		element.Drop += async delegate(object sender, DragEventArgs e)
		{
			ResetDropHighlight(sender);
			if (!e.DataView.Contains(StandardDataFormats.StorageItems))
			{
				return;
			}
			List<string> paths = await CollectDropPathsAsync(e);
			if (paths.Count == 0)
			{
				return;
			}
			await SendDroppedToAsync(device, paths);
		};
	}

	private void ResetDropHighlight(object sender)
	{
		if (sender is Border border)
		{
			border.BorderBrush = Ui.Stroke();
			border.BorderThickness = new Thickness(1.0);
		}
	}

	/// <summary>从拖放数据里取出本地路径（文件夹会展开成里面的文件）。</summary>
	private static async Task<List<string>> CollectDropPathsAsync(DragEventArgs e)
	{
		List<string> list = new List<string>();
		try
		{
			IReadOnlyList<IStorageItem> items = await e.DataView.GetStorageItemsAsync();
			foreach (IStorageItem item in items)
			{
				try
				{
					string text = item.Path;
					if (string.IsNullOrEmpty(text))
					{
						continue;
					}
					if (Directory.Exists(text))
					{
						foreach (string file in Directory.GetFiles(text, "*", SearchOption.AllDirectories))
						{
							list.Add(file);
						}
					}
					else if (File.Exists(text))
					{
						list.Add(text);
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return list;
	}

	/// <summary>拖放后直接发到指定设备（不改绑定关系）。</summary>
	private async Task SendDroppedToAsync(DeviceInfo device, List<string> paths)
	{
		if (_sendCts != null)
		{
			ToastWindow.Push("正在发送中", "等这一批发完再拖新的");
			return;
		}
		if (!device.IsOnline)
		{
			bool online = await DeviceService.IsOnlineAsync(device, 900);
			device.IsOnline = online;
			if (!online)
			{
				ToastWindow.Push(device.Name + " 不在线", "确认手机已开启华为分享、并和电脑在同一网络", isError: true);
				return;
			}
		}
		_sendCts = new CancellationTokenSource();
		_progressPanel.Visibility = Visibility.Visible;
		_cancelButton.Visibility = Visibility.Visible;
		_progressBar.IsIndeterminate = false;
		_progressBar.Value = 0.0;
		_resultText.Text = "";
		UpdateSendButton();
		Progress<SendProgress> progress = new Progress<SendProgress>(delegate(SendProgress p)
		{
			_progressBar.Value = p.Percent;
			string text = string.IsNullOrEmpty(p.SizeText) ? "" : p.SizeText;
			string text2 = string.IsNullOrEmpty(p.SpeedText) ? "" : p.SpeedText;
			_progressText.Text = (text + "   " + text2).Trim();
		});
		string target = device.Name;
		ToastWindow.Push("开始发送", $"{paths.Count} 个文件 → {target}");
		SendResult result;
		try
		{
			result = await SendService.SendAsync(device, paths, progress, _sendCts.Token);
		}
		catch (Exception ex)
		{
			result = new SendResult(false, ex.Message, -1);
		}
		_sendCts = null;
		_progressPanel.Visibility = Visibility.Collapsed;
		_cancelButton.Visibility = Visibility.Collapsed;
		_progressText.Text = "";
		_resultText.Text = result.Message;
		_resultText.Foreground = (result.Success ? Ui.Secondary() : Ui.Accent());
		UpdateSendButton();
		if (result.Success)
		{
			ToastWindow.Push("发送完成", $"已发送到 {target}");
		}
		else
		{
			ToastWindow.Push("发送失败", result.Message, isError: true);
		}
		RefreshHistory();
	}

	private void RefreshTargetCard()
	{
		if (!_built)
		{
			return;
		}
		if (_target == null)
		{
			_boundTitle.Text = "未选择设备";
			_boundSub.Text = "点下面设备列表里的任意一台，就是这一单的接收方";
			_boundState.Text = "";
			if (_unbindButton != null)
			{
				_unbindButton.Visibility = Visibility.Collapsed;
			}
			UpdateSendButton();
			return;
		}
		_boundTitle.Text = _target.Name;
		_boundSub.Text = _target.Ip + " · " + _target.KindText + " · 这一单就发给它";
		_boundState.Text = "已选";
		if (_unbindButton != null)
		{
			_unbindButton.Visibility = Visibility.Visible;
		}
		UpdateSendButton();
		RefreshOnlineState();
	}

	/// <summary>
	/// 清掉这一单选中的接收方。以前叫「解绑」——那是个会写进 app-settings.json、
	/// 跨重启保留的持久关系，端口一变就坏。现在只是清掉当前选择，不落盘。
	/// </summary>
	private void ClearTarget()
	{
		_target = null;
		RefreshTargetCard();
		RebuildDevicePanel();
		UpdateSendButton();
		FloatingDropWindow.Instance?.RefreshBound();
		ToastWindow.Push("已清除接收方", "重新点一台设备就能继续发");
	}

	private void RefreshOnlineState()
	{
		DeviceInfo? dev = _target;
		if (dev == null)
		{
			return;
		}
		Task.Run(async delegate
		{
			bool flag = await DeviceService.IsOnlineAsync(dev, 700);
			base.DispatcherQueue.TryEnqueue(delegate
			{
				if (_target != null && _target.Address == dev.Address)
				{
					_boundState.Text = (flag ? "在线" : "离线");
					_boundState.Foreground = (flag ? Ui.Accent() : Ui.Secondary());
				}
			});
		});
	}

	private void RefreshFiles()
	{
		if (!_built)
		{
			return;
		}
		_filePanel.Children.Clear();
		if (_files.Count == 0)
		{
			_fileSummary.Text = "尚未选择文件";
		}
		else
		{
			ulong num = 0uL;
			int num2 = 0;
			foreach (PendingFile file in _files)
			{
				num += file.Size;
				if (file.IsFolder)
				{
					num2++;
				}
				Grid grid = new Grid
				{
					ColumnSpacing = 8.0,
					Padding = new Thickness(6.0, 4.0, 6.0, 4.0)
				};
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = GridLength.Auto
				});
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				});
				grid.ColumnDefinitions.Add(new ColumnDefinition
				{
					Width = GridLength.Auto
				});
				grid.Children.Add(Ui.Icon(file.Glyph, 13.0, Ui.Secondary()));
				TextBlock textBlock = Ui.Ellipsis(file.Name, 12.0);
				Grid.SetColumn(textBlock, 1);
				grid.Children.Add(textBlock);
				TextBlock textBlock2 = Ui.Txt(file.SizeText, 11.0, bold: false, Ui.Secondary());
				Grid.SetColumn(textBlock2, 2);
				grid.Children.Add(textBlock2);
				_filePanel.Children.Add(grid);
			}
			int num3 = _files.Count - num2;
			_fileSummary.Text = $"{num3} 个文件" + ((num2 > 0) ? $" · {num2} 个文件夹" : "") + "   " + SendProgress.HumanSize(num);
		}
		_clearButton.IsEnabled = _files.Count > 0;
		UpdateSendButton();
	}

	private void UpdateSendButton()
	{
		if (!_built || _sendButton == null)
		{
			return;
		}
		bool flag = _files.Count > 0 && _target != null && _sendCts == null;
		_sendButton.IsEnabled = flag;
		_sendButton.Content = BuildSendContent((_target == null) ? ((_files.Count == 0) ? "先选文件" : "选一台设备") : ((_files.Count == 0) ? "先选文件" : "发送到 " + _target.Name));
	}

	private void RefreshReceiver()
	{
		if (!_built)
		{
			return;
		}
		bool isRunning = ReceiverService.IsRunning;
		_sync = true;
		try
		{
			if (_recvSwitch.IsOn != isRunning)
			{
				_recvSwitch.IsOn = isRunning;
			}
			bool flag = false;
			try
			{
				flag = EngineApi.hse_auto_accept() != 0;
			}
			catch
			{
			}
			if (_autoSwitch.IsOn != flag)
			{
				_autoSwitch.IsOn = flag;
			}
		}
		finally
		{
			_sync = false;
		}
		_heroStatusText.Text = (isRunning ? "正在接收" : "已停止");
		_heroStatusPill.Background = (isRunning ? Ui.Accent() : Ui.Layer());
		_heroStatusText.Foreground = (isRunning ? Ui.AccentText() : Ui.Secondary());
		_destText.Text = ReceiverService.CurrentDest;
		ReceiveWatcher watcher = ReceiveWatcher.Instance;
		if (watcher.IsReceiving)
		{
			_recvProgressPanel.Visibility = Visibility.Visible;
			_recvProgressBar.IsIndeterminate = true;
			_recvProgressText.Text = $"正在接收 {watcher.CurrentFile} · 已收 {SendProgress.HumanSize((ulong)watcher.CurrentBytes)}";
		}
		else
		{
			_recvProgressPanel.Visibility = Visibility.Collapsed;
		}
	}
	private void RefreshHistory()
	{
		if (!_built)
		{
			return;
		}
		List<TransferRecord> list = HistoryService.Read(8);
		var (num, num2, num3, num4) = HistoryService.Summarize(HistoryService.Read(200));
		_historyStats.Text = $"共 {num} 次 · 成功 {num2} 次 · 累计 {(double)num3 / 1048576.0:F1} MB · 平均 {(num4 > 0.0 ? $"{num4:F1} MB/s" : "—")}";
		_historyPanel.Children.Clear();
		if (list.Count == 0)
		{
			_historyPanel.Children.Add(Ui.Txt("还没有传输记录", 11.5, bold: false, Ui.Secondary()));
			return;
		}
		foreach (TransferRecord item in list)
		{
			Border row = new Border
			{
				CornerRadius = new CornerRadius(Ui.Radius),
				Padding = new Thickness(6.0, 5.0, 6.0, 5.0),
				Margin = new Thickness(0.0, 0.0, 0.0, 2.0)
			};
			Grid grid2 = new Grid
			{
				ColumnSpacing = 8.0
			};
			grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
			grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			grid2.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			grid2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			grid2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			FontIcon dirIcon = Ui.Icon(item.DirectionGlyph, 12.0, item.IsSuccess ? Ui.Secondary() : Ui.Accent());
			Grid.SetRowSpan(dirIcon, 2);
			grid2.Children.Add(dirIcon);
			TextBlock textBlock = Ui.Ellipsis(item.Files, 11.5);
			Grid.SetColumn(textBlock, 1);
			grid2.Children.Add(textBlock);
			TextBlock textBlock2 = Ui.Txt(item.Size, 11.0, bold: false, Ui.Secondary());
			Grid.SetColumn(textBlock2, 2);
			grid2.Children.Add(textBlock2);
			TextBlock textBlock3 = Ui.Txt(item.IsSuccess ? "" : "失败", 11.0, bold: false, Ui.Accent());
			Grid.SetColumn(textBlock3, 3);
			grid2.Children.Add(textBlock3);

			// 第二行：时间 / 方向 / 设备 / 落盘位置，接收类记录额外给出"存到哪儿"和打开按钮
			string where = Describe(item) ?? "";
			string sub = item.Time + " · " + item.Direction + " · " + item.Peer;
			if (!string.IsNullOrEmpty(where))
			{
				sub += " · " + where;
			}
			else if (!string.IsNullOrEmpty(item.Note))
			{
				sub += " · " + item.Note;
			}
			StackPanel subLine = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 6.0
			};
			subLine.Children.Add(Ui.Ellipsis(sub, 10.0, Ui.Secondary()));
			Grid.SetColumn(subLine, 1);
			Grid.SetColumnSpan(subLine, 3);
			Grid.SetRow(subLine, 1);
			grid2.Children.Add(subLine);

			string? folder = LocateFolderFor(item);
			if (folder != null)
			{
				Button open = MakeButton("打开", "\ue838", 0);
				open.FontSize = 12.0;
				open.Padding = new Thickness(6.0, 1.0, 8.0, 1.0);
				open.MinHeight = 0.0;
				string captured = folder;
				open.Click += delegate
				{
					OpenFolder(captured);
				};
				Grid.SetColumn(open, 3);
				Grid.SetRow(open, 1);
				grid2.Children.Add(open);
			}
			else if (item.Note.IndexOf("剪贴板", StringComparison.Ordinal) >= 0)
			{
				HistoryStore.Clip? clip = HistoryStore.LookupClipboard(ParseClipboardChars(item.Note), ParseTime(item.Time));
				if (clip != null)
				{
					Button copy = MakeButton("重新复制", "\ue8c8", 0);
					copy.FontSize = 12.0;
					copy.Padding = new Thickness(6.0, 1.0, 8.0, 1.0);
					copy.MinHeight = 0.0;
					string content = clip.Text;
					copy.Click += delegate
					{
						if (ClipboardWatcher.WriteClipboard(content))
						{
							ToastWindow.Push("已复制", content.Length + " 字已放回剪贴板");
						}
						else
						{
							ToastWindow.Push("复制失败", "剪贴板被别的程序占用，稍后再试", isError: true);
						}
					};
					Grid.SetColumn(copy, 3);
					Grid.SetRow(copy, 1);
					grid2.Children.Add(copy);
				}
			}
			row.Child = grid2;
			row.PointerEntered += delegate
			{
				row.Background = Ui.Layer();
			};
			row.PointerExited += delegate
			{
				row.Background = null;
			};
			_historyPanel.Children.Add(row);
		}
	}

	/// <summary>一条接收记录"存到哪儿了"的完整描述：真实路径 / 剪贴板内容摘要。</summary>
	private static string? Describe(TransferRecord record)
	{
		if (record.Direction != "接收")
		{
			return null;
		}
		if (record.Note.IndexOf("剪贴板", StringComparison.Ordinal) >= 0)
		{
			int chars = ParseClipboardChars(record.Note);
			HistoryStore.Clip? clip = HistoryStore.LookupClipboard(chars, ParseTime(record.Time));
			if (clip == null)
			{
				return "剪贴板" + (chars > 0 ? $"（{chars} 字，" : "（") + "内容未留存）";
			}
			return "剪贴板 · " + clip.Preview;
		}
		return LocateFile(record);
	}

	/// <summary>解析日志里的 "2026-12-04 22:24:30"。</summary>
	private static DateTime? ParseTime(string text)
	{
		if (DateTime.TryParse(text, out DateTime value))
		{
			return value;
		}
		return null;
	}

	/// <summary>从"已复制到剪贴板（90 字）"里取出 90。取不到返回 0。</summary>
	private static int ParseClipboardChars(string note)
	{
		try
		{
			int start = note.IndexOf('（');
			if (start < 0)
			{
				start = note.IndexOf('(');
			}
			if (start < 0)
			{
				return 0;
			}
			int end = note.IndexOf('字', start);
			if (end <= start + 1)
			{
				return 0;
			}
			string digits = note.Substring(start + 1, end - start - 1).Trim();
			if (int.TryParse(digits, out int value))
			{
				return value;
			}
		}
		catch
		{
		}
		return 0;
	}

	/// <summary>接收文件的真实落盘路径；剪贴板类记录没有文件，返回 null。</summary>
	private static string? LocateFile(TransferRecord record)
	{
		if (record.Direction != "接收" || record.Note.IndexOf("剪贴板", StringComparison.Ordinal) >= 0)
		{
			return null;
		}
		string first = record.Files.Split(';')[0].Trim();
		string? hit = HistoryStore.Lookup(first);
		if (hit != null)
		{
			return hit;
		}
		try
		{
			string text = Path.Combine(AppSettings.Current.EffectiveReceiveDir, first);
			if (File.Exists(text))
			{
				return text;
			}
		}
		catch
		{
		}
		return null;
	}

	private static string? LocateFolderFor(TransferRecord record)
	{
		string? text = LocateFile(record);
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		try
		{
			return Path.GetDirectoryName(text);
		}
		catch
		{
			return null;
		}
	}

	private static void OpenFolder(string folder)
	{
		// 已经开着就只把窗口拉到前面，避免重复开窗。
		ExplorerWindow.OpenOrFocus(folder);
	}

	private void RefreshSettings()
	{
		if (!_built)
		{
			return;
		}
		if (_nameBox != null && string.IsNullOrEmpty(_nameBox.Text))
		{
			_nameBox.Text = AppSettings.Current.DeviceName;
		}
		if (_floatSwitch != null)
		{
			_floatSwitch.IsOn = AppSettings.Current.FloatingVisible;
		}
		if (_menuText == null)
		{
			return;
		}
		bool flag = false;
		try
		{
			flag = ContextMenuService.IsInstalled;
		}
		catch
		{
		}
		_menuText.Text = (flag ? "已安装" : "未安装");
	}

	private void RecvSwitch_Toggled(object sender, RoutedEventArgs e)
	{
		if (!_built || _sync)
		{
			return;
		}
		try
		{
			if (_recvSwitch.IsOn)
			{
				StartReceiverAsync();
			}
			else
			{
				ReceiverService.Stop();
			}
		}
		catch (Exception ex)
		{
			ToastWindow.Push("切换接收状态失败", ex.Message, isError: true);
		}
		RefreshReceiver();
	}

	private async void StartReceiverAsync()
	{
		try
		{
			string dest = AppSettings.Current.EffectiveReceiveDir;
			string name = AppSettings.Current.EffectiveDeviceName;
			await Task.Run(delegate
			{
				ReceiverService.Start(dest, name, ReceiverService.DefaultPort);
			});
			RefreshReceiver();
		}
		catch (Exception ex)
		{
			ToastWindow.Push("启动接收失败", ex.Message, isError: true);
			RefreshReceiver();
		}
	}

	private void AutoSwitch_Toggled(object sender, RoutedEventArgs e)
	{
		if (!_built || _sync)
		{
			return;
		}
		try
		{
			EngineApi.hse_set_auto_accept(_autoSwitch.IsOn ? 1 : 0);
		}
		catch
		{
		}
	}

	private void FloatSwitch_Toggled(object sender, RoutedEventArgs e)
	{
		if (!_built)
		{
			return;
		}
		AppSettings.Current.FloatingVisible = _floatSwitch.IsOn;
		AppSettings.Current.Save();
		App.SetFloatingVisible(_floatSwitch.IsOn);
	}

	private async void SaveName_Click(object sender, RoutedEventArgs e)
	{
		string text = (_nameBox.Text ?? "").Trim();
		AppSettings.Current.DeviceName = text;
		AppSettings.Current.Save();
		try
		{
			_nameSaveButton.IsEnabled = false;
			await ReceiverService.RestartAsync(AppSettings.Current.EffectiveReceiveDir, AppSettings.Current.EffectiveDeviceName, ReceiverService.DefaultPort);
			ToastWindow.Push("设备名已保存", "手机上会显示：" + AppSettings.Current.EffectiveDeviceName);
		}
		catch (Exception ex)
		{
			ToastWindow.Push("切换设备名失败", ex.Message, isError: true);
		}
		finally
		{
			_nameSaveButton.IsEnabled = true;
		}
		RefreshReceiver();
	}

	private void OpenDest()
	{
		ExplorerWindow.OpenOrFocus(AppSettings.Current.EffectiveReceiveDir);
	}

	private async Task PickDestAsync()
	{
		try
		{
			FolderPicker folderPicker = new FolderPicker();
			Window? window = App.MainWindow;
			if (window != null)
			{
				InitializeWithWindow.Initialize(folderPicker, WindowNative.GetWindowHandle(window));
			}
			folderPicker.FileTypeFilter.Add("*");
			folderPicker.SuggestedStartLocation = PickerLocationId.Downloads;
			StorageFolder storageFolder = await folderPicker.PickSingleFolderAsync();
			if (storageFolder != null)
			{
				AppSettings.Current.ReceiveDir = storageFolder.Path;
				AppSettings.Current.Save();
				ReceiveWatcher.Instance.Rewatch();
				await ReceiverService.RestartAsync(storageFolder.Path, AppSettings.Current.EffectiveDeviceName, ReceiverService.DefaultPort);
				ToastWindow.Push("收件目录已更新", storageFolder.Path);
				RefreshReceiver();
			}
		}
		catch (Exception ex)
		{
			ToastWindow.Push("选择目录失败", ex.Message, isError: true);
		}
	}

	private async void PickButton_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			FileOpenPicker fileOpenPicker = new FileOpenPicker();
			Window? window = App.MainWindow;
			if (window != null)
			{
				InitializeWithWindow.Initialize(fileOpenPicker, WindowNative.GetWindowHandle(window));
			}
			fileOpenPicker.FileTypeFilter.Add("*");
			IReadOnlyList<StorageFile> readOnlyList = await fileOpenPicker.PickMultipleFilesAsync();
			if (readOnlyList != null && readOnlyList.Count != 0)
			{
				AddFiles(readOnlyList.Select((StorageFile f) => f.Path));
			}
		}
		catch (Exception ex)
		{
			ToastWindow.Push("选择文件失败", ex.Message, isError: true);
		}
	}

	public void AddFiles(IEnumerable<string> paths)
	{
		foreach (string path in paths)
		{
			if (string.IsNullOrEmpty(path) || _files.Any((PendingFile f) => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase)))
			{
				continue;
			}
			try
			{
				if (Directory.Exists(path))
				{
					_files.Add(new PendingFile
					{
						Path = path,
						Name = Path.GetFileName(path.TrimEnd('\\')) + "\\",
						IsFolder = true
					});
				}
				else if (File.Exists(path))
				{
					_files.Add(new PendingFile
					{
						Path = path,
						Name = Path.GetFileName(path),
						Size = (ulong)new FileInfo(path).Length
					});
				}
			}
			catch
			{
			}
		}
		RefreshFiles();
	}

	public void ClearFiles()
	{
		if (_sendCts == null)
		{
			_files.Clear();
			RefreshFiles();
		}
	}

	private void DropZone_DragOver(object sender, DragEventArgs e)
	{
		if (e.DataView.Contains(StandardDataFormats.StorageItems))
		{
			e.AcceptedOperation = DataPackageOperation.Copy;
		}
	}

	private async void DropZone_Drop(object sender, DragEventArgs e)
	{
		if (!e.DataView.Contains(StandardDataFormats.StorageItems))
		{
			return;
		}
		IEnumerable<string> paths = from i in await e.DataView.GetStorageItemsAsync()
			select i.Path into p
			where !string.IsNullOrEmpty(p)
			select p;
		AddFiles(paths);
	}

	private void ResetDropZone()
	{
	}

	private async Task ScanAsync()
	{
		try
		{
			_scanButton.IsEnabled = false;
			_scanRing.IsActive = true;
			_deviceStatus.Text = "正在扫描局域网…";
			List<DeviceInfo> list = await DeviceService.ScanNowAsync(6);
			_devices.Clear();
			_devices.AddRange(list.OrderByDescending((DeviceInfo d) => d.Name));
			// 记下签名，免得紧接着的 2 秒轮询又重建一遍同样的列表。
			_deviceSig = DeviceSignature(_devices);
			_deviceStatus.Text = ((list.Count == 0) ? "没发现设备，确认手机已开启「华为分享」并与电脑同一 Wi-Fi" : $"发现 {list.Count} 台设备");
			RebuildDevicePanel();
			_scanButton.IsEnabled = true;
			_scanRing.IsActive = false;
				RefreshTargetCard();
		}
		catch (Exception ex)
		{
			if (_deviceStatus != null)
			{
				_deviceStatus.Text = "扫描失败：" + ex.Message;
			}
			if (_scanRing != null)
			{
				_scanRing.IsActive = false;
			}
		}
	}

	private async void SendButton_Click(object sender, RoutedEventArgs e)
	{
		DeviceInfo target = _target;
		if (target == null || _files.Count == 0)
		{
			return;
		}
		_sendCts = new CancellationTokenSource();
		_progressPanel.Visibility = Visibility.Visible;
		_cancelButton.Visibility = Visibility.Visible;
		_progressBar.Value = 0.0;
		_resultText.Text = "";
		UpdateSendButton();
		Progress<SendProgress> progress = new Progress<SendProgress>(delegate(SendProgress p)
		{
			_progressBar.Value = p.Percent;
			string text = string.IsNullOrEmpty(p.SizeText) ? "" : p.SizeText;
			string text2 = string.IsNullOrEmpty(p.SpeedText) ? "" : p.SpeedText;
			_progressText.Text = (text + "   " + text2).Trim();
		});
		List<string> files = _files.Select((PendingFile f) => f.Path).ToList();
		SendResult sendResult;
		try
		{
			sendResult = await SendService.SendAsync(target, files, progress, _sendCts.Token);
		}
		catch (Exception ex)
		{
			sendResult = new SendResult(false, ex.Message, -1);
		}
		_sendCts = null;
		_progressPanel.Visibility = Visibility.Collapsed;
		_cancelButton.Visibility = Visibility.Collapsed;
		_resultText.Text = sendResult.Message;
		_resultText.Foreground = sendResult.Success ? Ui.Secondary() : Ui.Accent();
		UpdateSendButton();
		if (sendResult.Success)
		{
			ToastWindow.Push("发送完成", $"已发送到 {target.Name}");
			_files.Clear();
			RefreshFiles();
		}
		else
		{
			ToastWindow.Push("发送失败", sendResult.Message, isError: true);
		}
		RefreshHistory();
	}

	private void CancelButton_Click(object sender, RoutedEventArgs e)
	{
		_sendCts?.Cancel();
		SendService.Cancel();
		_progressPanel.Visibility = Visibility.Collapsed;
		_cancelButton.Visibility = Visibility.Collapsed;
		_resultText.Text = "已取消";
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void Connect(int connectionId, object target)
	{
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public IComponentConnector GetBindingConnector(int connectionId, object target)
	{
		return null;
	}
}











