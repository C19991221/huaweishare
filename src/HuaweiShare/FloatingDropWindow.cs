using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using HuaweiShare.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Graphics;

namespace HuaweiShare;

public sealed class FloatingDropWindow : Window
{
	// 字号提到 12 之后 116 宽装不下「拖文件直发」+ 徽标 + 关闭键，横向放一点余量。
	private const double WidthDip = 132.0;

	private const double HeightDip = 56.0;

	[DllImport("user32.dll")]
	private static extern bool GetCursorPos(out POINT p);

	[StructLayout(LayoutKind.Sequential)]
	private struct POINT
	{
		public int X;

		public int Y;
	}

	private readonly Border _root;

	private readonly Grid _stack;

	private readonly Border _badge;

	private readonly FontIcon _badgeIcon;

	private readonly TextBlock _titleText;

	private readonly TextBlock _hintText;

	private readonly Border _track;

	private readonly Border _fill;

	private readonly Button _closeButton;

	private readonly DispatcherTimer _pinTimer;

	private bool _hover;

	private bool _busy;

	private bool _dragging;

	private bool _dragOver;

	private double _percent;

	private PointInt32 _dragStartWindow;

	private POINT _dragStartCursor;

	private double _scale = 1.0;

	private static readonly LinearGradientBrush DarkBackground = MakeGradient(
		Windows.UI.Color.FromArgb(255, 62, 67, 76),
		Windows.UI.Color.FromArgb(255, 30, 33, 38));

	private static readonly LinearGradientBrush LightBackground = MakeGradient(
		Windows.UI.Color.FromArgb(255, 253, 253, 254),
		Windows.UI.Color.FromArgb(255, 236, 238, 242));

	private static readonly LinearGradientBrush AccentFill = MakeGradient(
		Windows.UI.Color.FromArgb(255, 88, 150, 255),
		Windows.UI.Color.FromArgb(255, 40, 104, 226));

	private static readonly Brush LightHint = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 200, 200, 200));

	private static readonly Brush DarkHint = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 96, 96, 96));

	public static FloatingDropWindow? Instance { get; private set; }

	/// <summary>悬浮窗文字色：深色底用白字，浅色底用深字。</summary>
	internal static Brush TitleBrush()
	{
		return new SolidColorBrush(Ui.IsDark() ? Windows.UI.Color.FromArgb(255, 244, 244, 246) : Windows.UI.Color.FromArgb(255, 32, 32, 32));
	}

	public bool IsClosed { get; private set; }

	public FloatingDropWindow()
	{
		Instance = this;
		base.Title = "投递到手机";
		_badgeIcon = Ui.Icon("\ue72d", 12.0, Ui.AccentText());
		_badgeIcon.HorizontalAlignment = HorizontalAlignment.Center;
		_badgeIcon.VerticalAlignment = VerticalAlignment.Center;
		_badge = new Border
		{
			Width = 24.0,
			Height = 24.0,
			CornerRadius = new CornerRadius(Ui.Radius),
			Background = AccentFill,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Left,
			Child = _badgeIcon
		};
		_titleText = Ui.Txt("拖文件直发", 12.0, bold: true, FloatingDropWindow.TitleBrush());
		_titleText.TextWrapping = TextWrapping.NoWrap;
		_titleText.TextTrimming = TextTrimming.CharacterEllipsis;
		// 12 是官方可读性下限（Caption）。原来写的 8.5 在 125%/150% 下会被舍入成
		// 半像素，字形边缘发灰 —— 悬浮窗小，但小字更经不起这种模糊。
		_hintText = Ui.Txt("先绑定设备", 12.0, bold: false, Ui.Secondary());
		_hintText.TextWrapping = TextWrapping.NoWrap;
		_hintText.TextTrimming = TextTrimming.CharacterEllipsis;
		_hintText.Opacity = 0.9;
		_track = new Border
		{
			// 2.5 在 100% 缩放下是 2.5 物理像素，DWM 只能取整成 2 或 3，进度条会一条粗一条细。
			Height = 3.0,
			CornerRadius = new CornerRadius(0.0, 0.0, Ui.Radius, Ui.Radius),
			Background = new SolidColorBrush(Windows.UI.Color.FromArgb(45, 255, 255, 255)),
			HorizontalAlignment = HorizontalAlignment.Stretch,
			VerticalAlignment = VerticalAlignment.Bottom,
			Child = null,
			Visibility = Visibility.Collapsed
		};
		_fill = new Border
		{
			Height = 3.0,
			CornerRadius = new CornerRadius(0.0),
			Background = Ui.Accent(),
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Bottom,
			Width = 0.0,
			Visibility = Visibility.Collapsed
		};
		_closeButton = new Button
		{
			Content = Ui.Icon("\ue711", 12.0, FloatingDropWindow.TitleBrush()),
			Padding = new Thickness(0.0),
			CornerRadius = new CornerRadius(Ui.Radius),
			Background = new SolidColorBrush(Windows.UI.Color.FromArgb(90, 0, 0, 0)),
			BorderThickness = new Thickness(0.0),
			MinWidth = 0.0,
			MinHeight = 0.0,
			Width = 20.0,
			Height = 20.0,
			Opacity = 0.0,
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Top,
			Margin = new Thickness(0.0, 3.0, 3.0, 0.0)
		};
		_closeButton.Click += delegate
		{
			AppSettings.Current.FloatingVisible = false;
			AppSettings.Current.Save();
			HideWindow();
		};
		_stack = BuildLayout();
		Grid grid = new Grid
		{
			Clip = null
		};
		grid.Children.Add(_stack);
		grid.Children.Add(_track);
		grid.Children.Add(_fill);
		grid.Children.Add(_closeButton);
		_root = new Border
		{
			Background = DarkBackground,
			BorderBrush = EdgeBrush(62),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(Ui.Radius),
			Padding = new Thickness(0.0),
			Width = WidthDip,
			Height = HeightDip,
			Child = grid
		};
		_root.SizeChanged += delegate
		{
			UpdateFill();
		};
		_root.PointerEntered += delegate
		{
			_hover = true;
			ApplyHover();
		};
		_root.PointerExited += delegate
		{
			_hover = false;
			ApplyHover();
		};
		_root.AllowDrop = true;
		_root.DragOver += OnDragOver;
		_root.DragLeave += OnDragLeave;
		_root.Drop += OnDrop;
		_root.PointerPressed += OnPointerPressed;
		_root.PointerMoved += OnPointerMoved;
		_root.PointerReleased += OnPointerReleased;
		_root.PointerCanceled += OnPointerReleased;
		_root.PointerCaptureLost += OnPointerReleased;
		base.Content = _root;
		_pinTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(1200.0)
		};
		_pinTimer.Tick += delegate
		{
			try
			{
				Win32Window.ForceTopMost(WindowNative.GetWindowHandle(this));
			}
			catch
			{
			}
		};
		ApplyTheme();
		SetupWindow();
		RefreshBound();
	}

	private static LinearGradientBrush MakeGradient(Windows.UI.Color from, Windows.UI.Color to)
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush
		{
			StartPoint = new Point(0.0, 0.0),
			EndPoint = new Point(1.0, 1.0)
		};
		linearGradientBrush.GradientStops.Add(new GradientStop
		{
			Color = from,
			Offset = 0.0
		});
		linearGradientBrush.GradientStops.Add(new GradientStop
		{
			Color = to,
			Offset = 1.0
		});
		return linearGradientBrush;
	}

	private static Brush EdgeBrush(byte alpha)
	{
		return new SolidColorBrush(Windows.UI.Color.FromArgb(alpha, 255, 255, 255));
	}

	private Grid BuildLayout()
	{
		Grid grid = new Grid
		{
			Padding = new Thickness(9.0, 6.0, 9.0, 7.0),
			ColumnSpacing = 7.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.Children.Add(_badge);
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 1.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(_titleText);
		stackPanel.Children.Add(_hintText);
		Grid.SetColumn(stackPanel, 1);
		grid.Children.Add(stackPanel);
		return grid;
	}

	private void ApplyTheme()
	{
		try
		{
			bool flag = Ui.IsDark();
			_root.Background = (flag ? DarkBackground : LightBackground);
			_titleText.Foreground = TitleBrush();
			_hintText.Foreground = (flag ? LightHint : DarkHint);
		}
		catch
		{
		}
	}

	private void ApplyHover()
	{
		try
		{
			_closeButton.Opacity = ((_hover || _busy) ? 1.0 : 0.0);
			if (!_dragOver)
			{
				_root.BorderBrush = EdgeBrush((byte)(_hover ? 104 : 62));
			}
		}
		catch
		{
		}
	}

	private void SetupWindow()
	{
		try
		{
			if (base.AppWindow.Presenter is OverlappedPresenter overlappedPresenter)
			{
				overlappedPresenter.IsResizable = false;
				overlappedPresenter.IsMaximizable = false;
				overlappedPresenter.IsMinimizable = false;
				overlappedPresenter.SetBorderAndTitleBar(hasBorder: false, hasTitleBar: false);
				overlappedPresenter.IsAlwaysOnTop = true;
			}
			base.ExtendsContentIntoTitleBar = true;
			nint windowHandle = WindowNative.GetWindowHandle(this);
			_scale = Win32Window.ScaleFor(windowHandle);
			base.AppWindow.IsShownInSwitchers = false;
			Win32Window.MakeBorderless(windowHandle);
			Win32Window.ClearSystemBorder(windowHandle);
			Win32Window.AllowTinyWindow(windowHandle);
			Win32Window.PinTopMost(windowHandle);
			Resize();
			RestorePosition();
			base.AppWindow.Closing += delegate
			{
				_pinTimer.Stop();
				SavePosition();
				IsClosed = true;
				Instance = null;
			};
		}
		catch (Exception ex)
		{
			MainWindow.Log("悬浮窗初始化异常: " + ex.Message);
		}
	}

	private void Resize()
	{
		try
		{
			double num = base.Content?.XamlRoot?.RasterizationScale ?? _scale;
			if (num <= 0.0)
			{
				num = 1.0;
			}
			_scale = num;
			// 圆角交给 DWM：SetWindowRgn 用的是 1-bit 掩模，没有抗锯齿，
			// 半径在 125%/150% 下必然是非整数像素，圆角会出现阶梯锯齿；
			// 而且设了 region 之后 DWM 认为这是「异形窗口」，直接不给阴影，
			// 悬浮窗就像贴纸一样浮在桌面上。主窗口早就走的是 DWM 这条路。
			Win32Window.ApplyRoundedCorners(WindowNative.GetWindowHandle(this));
			base.AppWindow.Resize(new SizeInt32((int)Math.Round(WidthDip * num), (int)Math.Round(HeightDip * num)));
		}
		catch
		{
		}
	}

	private void RestorePosition()
	{
		try
		{
			AppSettings appSettings = AppSettings.Current;
			RectInt32 workArea = DisplayArea.GetFromWindowId(base.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
			SizeInt32 size = base.AppWindow.Size;
			int num = 20;
			int x;
			int y;
			if (appSettings.FloatingX == int.MinValue || appSettings.FloatingY == int.MinValue)
			{
				x = workArea.X + workArea.Width - size.Width - num;
				y = workArea.Y + workArea.Height - size.Height - num;
			}
			else
			{
				x = Math.Clamp(appSettings.FloatingX, workArea.X, workArea.X + Math.Max(0, workArea.Width - size.Width));
				y = Math.Clamp(appSettings.FloatingY, workArea.Y, workArea.Y + Math.Max(0, workArea.Height - size.Height));
			}
			base.AppWindow.Move(new PointInt32(x, y));
		}
		catch
		{
		}
	}

	private void SavePosition()
	{
		try
		{
			PointInt32 position = base.AppWindow.Position;
			AppSettings.Current.FloatingX = position.X;
			AppSettings.Current.FloatingY = position.Y;
			AppSettings.Current.Save();
		}
		catch
		{
		}
	}

	/// <summary>
	/// 刷新悬浮窗上那两行提示。已经没有「绑定设备」这个概念了：
	/// 悬浮窗自己不知道这一单要发给谁，只有拖进来之后现场选。
	/// </summary>
	public void RefreshBound()
	{
		try
		{
			if (_busy)
			{
				return;
			}
			_titleText.Text = "拖文件直发";
			_hintText.Text = "松手选设备";
			_badgeIcon.Glyph = "\ue72d";
		}
		catch
		{
		}
	}

	public async Task SendPathsAsync(List<string> paths)
	{
		await SendPathsAsync(paths, null);
	}

	/// <summary>
	/// 往悬浮窗上挂一次发送。<paramref name="target"/> 是明确点名的设备
	/// （右键菜单里点了某台设备就是这种），为 null 时弹窗让用户现场选。
	///
	/// 以前这里会回落到「绑定设备」，而绑定记的是上次的端口——手机重开一次
	/// 华为分享端口就变了，于是拖进来的文件全打到死端口上，表现是松手之后
	/// 什么都没发生。现在不再持久化目标，没点名就一定弹窗选。
	/// </summary>
	public async Task SendPathsAsync(List<string> paths, DeviceInfo? target)
	{
		if (paths.Count != 0)
		{
			await SendAsync(paths, target);
		}
	}

	public void ShowWindow()
	{
		try
		{
			IsClosed = false;
			base.AppWindow.Show();
			base.AppWindow.MoveInZOrderAtTop();
			Resize();
			RestorePositionIfOffscreen();
			RefreshBound();
			nint windowHandle = WindowNative.GetWindowHandle(this);
			Win32Window.PinTopMost(windowHandle);
			Win32Window.ForceTopMostVisible(windowHandle);
			_pinTimer.Start();
		}
		catch
		{
		}
	}

	public void HideWindow()
	{
		try
		{
			_pinTimer.Stop();
			SavePosition();
			base.AppWindow.Hide();
		}
		catch
		{
		}
	}

	private void RestorePositionIfOffscreen()
	{
		try
		{
			RectInt32 workArea = DisplayArea.GetFromWindowId(base.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
			PointInt32 position = base.AppWindow.Position;
			SizeInt32 size = base.AppWindow.Size;
			if (position.X + size.Width < workArea.X + 40 || position.X > workArea.X + workArea.Width - 40 || position.Y + size.Height < workArea.Y + 40 || position.Y > workArea.Y + workArea.Height - 40)
			{
				RestorePosition();
			}
		}
		catch
		{
		}
	}

	private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
	{
		try
		{
			POINT p;
			GetCursorPos(out p);
			_dragStartCursor = p;
			_dragStartWindow = base.AppWindow.Position;
			_dragging = true;
			_root.CapturePointer(e.Pointer);
			e.Handled = true;
		}
		catch
		{
		}
	}

	private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
	{
		if (!_dragging)
		{
			return;
		}
		try
		{
			POINT p;
			GetCursorPos(out p);
			base.AppWindow.Move(new PointInt32(_dragStartWindow.X + (p.X - _dragStartCursor.X), _dragStartWindow.Y + (p.Y - _dragStartCursor.Y)));
			e.Handled = true;
		}
		catch
		{
		}
	}

	private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
	{
		if (!_dragging)
		{
			return;
		}
		_dragging = false;
		try
		{
			_root.ReleasePointerCapture(e.Pointer);
		}
		catch
		{
		}
		SavePosition();
	}

	private void OnDragOver(object sender, DragEventArgs e)
	{
		if (!e.DataView.Contains(StandardDataFormats.StorageItems))
		{
			return;
		}
		e.AcceptedOperation = DataPackageOperation.Copy;
		e.DragUIOverride.IsCaptionVisible = true;
		e.DragUIOverride.Caption = "松手即发送";
		if (!_dragOver)
		{
			_dragOver = true;
			_root.BorderBrush = Ui.Accent();
			_badge.Background = Ui.Accent();
			_badgeIcon.Glyph = "\ue724";
			_titleText.Text = "松手发送";
			_hintText.Text = "发送到手机";
			_closeButton.Opacity = 0.0;
		}
	}

	private void OnDragLeave(object sender, DragEventArgs e)
	{
		_dragOver = false;
		ResetSurface();
	}

	private async void OnDrop(object sender, DragEventArgs e)
	{
		// 标记已处理：不写这一句时，同一个 drop 会沿可视树继续往上冒泡，
		// 上层若也挂了 Drop 就会再收一次 —— 表现就是「拖 4 个变 8 个」。
		e.Handled = true;
		_dragOver = false;
		ResetSurface();
		if (!e.DataView.Contains(StandardDataFormats.StorageItems))
		{
			return;
		}
		List<string> list = (from i in await e.DataView.GetStorageItemsAsync()
			select i.Path into p
			where !string.IsNullOrEmpty(p)
			select p).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		MainWindow.Log("悬浮窗接住拖放: " + list.Count + " 项 | " + string.Join(" | ", list));
		if (list.Count != 0)
		{
			await SendAsync(list);
		}
	}

	private void ResetSurface()
	{
		_dragOver = false;
		_root.BorderBrush = EdgeBrush(62);
		_badge.Background = AccentFill;
		_badgeIcon.Glyph = "\ue72d";
		_track.Visibility = Visibility.Collapsed;
		_fill.Visibility = Visibility.Collapsed;
		_percent = 0.0;
		RefreshBound();
		ApplyHover();
	}

	private void UpdateFill()
	{
		try
		{
			double num = _root.ActualWidth - 2.0;
			if (num < 0.0)
			{
				num = 0.0;
			}
			_fill.Width = Math.Max(0.0, num * Math.Clamp(_percent, 0.0, 100.0) / 100.0);
		}
		catch
		{
		}
	}

	private async Task SendAsync(List<string> paths, DeviceInfo? target = null)
	{
		MainWindow.Log("悬浮窗发送: 进入 文件数=" + paths.Count + " 点名=" + (target?.Name ?? "(无)") + " busy=" + _busy);
		if (_busy)
		{
			// 上一次发送卡住没收尾时，后面的请求会被这里静默吃掉，
			// 表现就是「拖了没反应」。至少留条日志，别再无声无息。
			MainWindow.Log("悬浮窗发送: 上一单还没结束，本次忽略");
			return;
		}
		// 只用点名设备。没有点名就弹窗现场选——不再回落到任何持久化的绑定目标。
		DeviceInfo? dev = target;
		MainWindow.Log("悬浮窗发送: 目标=" + (dev?.Name ?? "(null)") + " " + (dev?.Address ?? ""));
		if (dev == null)
		{
			// 没点名时不能替用户挑一台就发——那等于把文件发给了陌生人。
			// 交给选择弹窗，让用户自己点要发给谁。
			_titleText.Text = "选设备";
			_hintText.Text = "请选择接收方";
			SendPopupWindow.ShowFiles(paths.ToArray());
			await Task.Delay(1200);
			ResetSurface();
			return;
		}
		_busy = true;
		ApplyHover();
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
		_percent = 0.0;
		_track.Visibility = Visibility.Visible;
		_fill.Visibility = Visibility.Visible;
		UpdateFill();
		_badgeIcon.Glyph = "\ue724";
		_titleText.Text = "发送中";
		_hintText.Text = $"{paths.Count} 项 · 0%";
		Progress<SendProgress> progress = new Progress<SendProgress>(delegate(SendProgress p)
		{
			_percent = p.Percent;
			UpdateFill();
			_hintText.Text = string.IsNullOrEmpty(p.SpeedText) ? $"{paths.Count} 项 · {p.Percent:F0}%" : $"{p.Percent:F0}% · {p.SpeedText}";
		});
		SendResult sendResult;
		try
		{
			MainWindow.Log("悬浮窗发送: 调用引擎 → " + dev.Address + " " + paths.Count + " 项");
			sendResult = await SendService.SendAsync(dev, paths, progress, CancellationToken.None);
			MainWindow.Log("悬浮窗发送: 引擎返回 success=" + sendResult.Success + " code=" + sendResult.Code + " msg=" + sendResult.Message);
		}
		catch (Exception ex)
		{
			MainWindow.Log("悬浮窗发送: 异常 " + ex.GetType().Name + " " + ex.Message);
			sendResult = new SendResult(false, ex.Message, -1);
		}
		_busy = false;
		ApplyHover();
		if (sendResult.Success)
		{
			_percent = 100.0;
			UpdateFill();
			_badgeIcon.Glyph = "\ue73e";
			_titleText.Text = "已发送";
			_hintText.Text = $"{paths.Count} 项 · {SendProgress.HumanSize(total)}";
			await Task.Delay(1800);
		}
		else
		{
			_badgeIcon.Glyph = "\ue7ba";
			_titleText.Text = "发送失败";
			_hintText.Text = Shorten(sendResult.Message, 14);
			await Task.Delay(4200);
		}
		ResetSurface();
	}

	private static string Shorten(string? text, int max)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		text = text.Replace("\r", " ").Replace("\n", " ");
		return (text.Length <= max) ? text : (text.Substring(0, max) + "…");
	}

	public void CloseWindow()
	{
		try
		{
			_pinTimer.Stop();
			SavePosition();
			IsClosed = true;
			Instance = null;
			Close();
		}
		catch
		{
		}
	}
}





