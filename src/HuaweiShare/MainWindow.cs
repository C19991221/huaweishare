using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using HuaweiShare.Services;
using HuaweiShare.Views;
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
public sealed class MainWindow : Window, IComponentConnector
{
	private nint _hWnd;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Grid AppTitleBar;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private NavigationView Nav;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Frame ContentFrame;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button CloseButton;

	/// <summary>标题栏自绘的最小化 / 最大化按钮（见 <see cref="BuildCaptionButtons"/>）。</summary>
	private Button? _minButton;

	private Button? _maxButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	private bool _restoring;

	/// <summary>
	/// 右键菜单同步定时器。必须用字段持有：
	/// <see cref="Microsoft.UI.Dispatching.DispatcherQueueTimer"/> 只被局部变量引用时，
	/// 方法一返回就可能被 GC 回收，Tick 只会触发一次（或几次）然后彻底停摆。
	/// </summary>
	private Microsoft.UI.Dispatching.DispatcherQueueTimer? _contextMenuTimer;

	public MainWindow()
	{
		InitializeComponent();
		base.Title = "HuaweiShare";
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
				overlappedPresenter.IsResizable = true;
				overlappedPresenter.IsMaximizable = true;
				overlappedPresenter.IsMinimizable = true;
				// 用系统原生标题栏：带图标、标题、最小化 / 最大化 / 关闭三连，
				// 跟随 Windows 10/11 的主题与 DPI，Aero Snap、双击最大化、
				// 拖动到屏幕边缘分屏这些行为全都由系统负责。
				// 之前是 SetBorderAndTitleBar(false,false) + 自绘标题栏，
				// 结果只剩一个关闭键 —— 用户看到的就是「没有窗口大小、没有收起」。
				overlappedPresenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: true);
			}
			// 自绘标题栏那套补丁（WM_NCCALCSIZE 抠掉非客户区、裁顶边、去掉调整边框）
			// 在原生标题栏下必须全部停用，否则会把系统画的标题栏和边框一起抹掉。
			Win32Window.UseNativeChrome = true;
			base.ExtendsContentIntoTitleBar = false;
			if (AppTitleBar != null)
			{
				AppTitleBar.Visibility = Visibility.Collapsed;
			}
			double num = Win32Window.ScaleFor(WindowNative.GetWindowHandle(this));
			base.AppWindow.Resize(new SizeInt32((int)Math.Round(1100.0 * num), (int)Math.Round(900.0 * num)));
			CenterOnScreen();
			// 最大化 / 还原时窗口矩形会变，之前裁顶边用的 region 会错位（表现为内容被裁一截），
			// 而系统在最大化状态下本来就不画那条 1px 边框，所以状态一变就清掉 region，
			// 非最大化时再补上。
			base.AppWindow.Changed += delegate(AppWindow sender, AppWindowChangedEventArgs args)
			{
				try
				{
					if (!args.DidPositionChange && !args.DidSizeChange)
					{
						return;
					}
					bool zoomed = Win32Window.IsMaximized(_hWnd);
					if (zoomed)
					{
						Win32Window.UnsetTrim(_hWnd);
					}
					else if (!_restoring)
					{
						_restoring = true;
						base.DispatcherQueue.TryEnqueue(delegate
						{
							_restoring = false;
							Win32Window.RetrimTopLine(_hWnd);
						});
					}
				}
				catch
				{
				}
			};
			// 点标题栏的 X 只收进托盘，不能真的关掉窗口。
			// 这里必须 args.Cancel = true：只调 HideToTray() 的话窗口照样会被销毁，
			// 之后托盘和菜单里的「打开主界面」都拿一个已死的 AppWindow，
			// 表现就是「进不了主页面」——进程还在，界面再也出不来。
			// 自绘标题栏那会儿 X 是自定义按钮、直接走 HideToTray()，所以这个坑
			// 直到换回系统原生标题栏（X 走 WM_CLOSE → Closing）才暴露。
			base.AppWindow.Closing += delegate(AppWindow sender, AppWindowClosingEventArgs args)
			{
				if (App.IsQuitting)
				{
					return;
				}
				args.Cancel = true;
				HideToTray();
			};
			_hWnd = WindowNative.GetWindowHandle(this);
			Win32Window.ApplyRoundedCorners(_hWnd);
			Win32Window.ApplyDarkFrame(_hWnd);
			ApplyShellBackground();
		}
		catch
		{
		}
		Ui.SetDark(ResolveDark());
		ContentFrame.Navigate(typeof(SendPage));
		Nav.SelectedItem = Nav.MenuItems[0];
		BuildMenuBar();
		ApplyShellBackground();
		ScheduleDump();
		try
		{
			Microsoft.UI.Dispatching.DispatcherQueueTimer? frameTimer = base.DispatcherQueue.CreateTimer();
			frameTimer.Interval = TimeSpan.FromMilliseconds(260.0);
			frameTimer.Tick += delegate
			{
				frameTimer.Stop();
				try
				{
					Win32Window.RemoveResizeBorder(_hWnd);
					Win32Window.ClearSystemBorder(_hWnd, Ui.IsDark());
					Win32Window.ApplyRoundedCorners(_hWnd);
					Win32Window.TrimTopLine(_hWnd);
				}
				catch
				{
				}
			};
			frameTimer.Start();
		}
		catch
		{
		}
		try
		{
			Nav.IsPaneVisible = false;
			Nav.IsPaneToggleButtonVisible = false;
			Nav.IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed;
			Nav.AlwaysShowHeader = false;
			Nav.IsSettingsVisible = false;
			Nav.SelectionChanged -= Nav_SelectionChanged;
		}
		catch
		{
		}
		WatchTheme();
	}


	/// <summary>跟随系统深浅色：WinUI 的 ActualThemeChanged 只在窗口主题真的变了时来，
	/// 再挂一个每 3 秒读注册表的兜底，因为设置里切主题时窗口不一定收到通知。</summary>
	private void WatchTheme()
	{
		try
		{
			if (base.Content is FrameworkElement rootElement)
			{
				rootElement.ActualThemeChanged += delegate
				{
					OnSystemThemeChanged();
				};
			}
		}
		catch
		{
		}
		try
		{
			Microsoft.UI.Dispatching.DispatcherQueueTimer? themeTimer = base.DispatcherQueue.CreateTimer();
			themeTimer.Interval = TimeSpan.FromSeconds(3.0);
			themeTimer.Tick += delegate
			{
				try
				{
					if (SystemIsDark() != Ui.IsDark())
					{
						OnSystemThemeChanged();
					}
				}
				catch
				{
				}
			};
			themeTimer.Start();
		}
		catch
		{
		}
		// 右键菜单要跟着在线设备变：装了菜单就每隔几秒对一次账，
		// 设备增删、改名、上下线都会在下一次右键时体现出来。
		StartMenuDeviceTimer();
	}

	/// <summary>
	/// 周期性把「当前在线的设备」同步到右键菜单的级联项里。
	/// 顺带在升级后自动把老版本写坏的（<c>"*"</c> 占位符）纠正成 <c>"%1"</c>，
	/// 否则用户升级了却还是右键没反应。
	/// </summary>
	private void StartMenuDeviceTimer()
	{
		try
		{
			ContextMenuService.LogSink = Log;
			_contextMenuTimer = base.DispatcherQueue.CreateTimer();
			_contextMenuTimer.Interval = TimeSpan.FromSeconds(5.0);
			_contextMenuTimer.Tick += delegate
			{
				try
				{
					// 老版本菜单（根上挂 command、命令行是 "*"）点了没反应，
					// 升级上来的用户不该需要手动重装，检测到就直接迁移。
					if (ContextMenuService.HasLegacy)
					{
						ContextMenuService.Install();
						Log("右键菜单已从旧版迁移（\"*\" → \"%1\"）");
					}
					else if (!ContextMenuService.IsInstalled)
					{
						return;
					}
					else if (!ContextMenuService.IsCurrent)
					{
						ContextMenuService.Install();
						Log("右键菜单命令行已升级为 \"%1\"");
					}
					ContextMenuService.RefreshDevices(DeviceService.ReadLiveDevices());
				}
				catch (Exception ex)
				{
					Log("右键菜单同步异常: " + ex.GetType().Name + " " + ex.Message);
				}
			};
			_contextMenuTimer.Start();
			Log("右键菜单同步已启动（每 5 秒）");
		}
		catch (Exception ex)
		{
			Log("右键菜单同步启动失败: " + ex.GetType().Name + " " + ex.Message);
		}
	}

	public void DumpVisualTree()
	{
		try
		{
			System.Text.StringBuilder sb = new System.Text.StringBuilder();
			DumpNode(sb, base.Content as DependencyObject, 0);
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "hshare-tree.txt"), sb.ToString());
		}
		catch (Exception ex)
		{
			Log("dump 异常: " + ex);
		}
	}

	private void DumpNode(System.Text.StringBuilder sb, DependencyObject? node, int depth)
	{
		if (node == null || depth > 14)
		{
			return;
		}
		FrameworkElement frameworkElement = node as FrameworkElement;
		string text = new string(' ', depth * 2) + node.GetType().Name;
		if (frameworkElement != null)
		{
			if (!string.IsNullOrEmpty(frameworkElement.Name))
			{
				text = text + " #" + frameworkElement.Name;
			}
			text += $" [{frameworkElement.ActualWidth:0}x{frameworkElement.ActualHeight:0}]";
			try
			{
				Windows.Foundation.Point point = frameworkElement.TransformToVisual(base.Content as UIElement).TransformPoint(new Windows.Foundation.Point(0.0, 0.0));
				text += $" @{point.X:0},{point.Y:0}";
			}
			catch
			{
			}
			if (frameworkElement is Panel panel && panel.Background != null)
			{
				text += " bg=" + panel.Background.GetType().Name;
			}
			else if (frameworkElement is Border border && border.Background != null)
			{
				text += " bg=" + border.Background.GetType().Name;
			}
			else if (frameworkElement is Control control && control.Background != null)
			{
				text += " bg=" + control.Background.GetType().Name;
			}
		}
		sb.AppendLine(text);
		int childrenCount = VisualTreeHelper.GetChildrenCount(node);
		for (int i = 0; i < childrenCount; i++)
		{
			DumpNode(sb, VisualTreeHelper.GetChild(node, i), depth + 1);
		}
	}

	/// <summary>读注册表里的系统深浅色（AppsUseLightTheme=0 表示深色），
	/// 比 Application.RequestedTheme 可靠：后者在跟随系统时可能仍是默认值。</summary>
	public static bool SystemIsDark()
	{
		try
		{
			string? force = Environment.GetEnvironmentVariable("HSHARE_THEME");
			if (!string.IsNullOrEmpty(force))
			{
				return force.Equals("dark", StringComparison.OrdinalIgnoreCase);
			}
			object? value = Microsoft.Win32.Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", null);
			if (value is int num)
			{
				return num == 0;
			}
		}
		catch
		{
		}
		return Ui.IsDark();
	}

	private bool ResolveDark()
	{
		return SystemIsDark();
	}

	/// <summary>系统主题切换时重建界面。</summary>
	public void OnSystemThemeChanged()
	{
		try
		{
			bool dark = SystemIsDark();
			bool changed = dark != Ui.IsDark();
			Ui.SetDark(dark);
			if (AppTitleBar != null)
			{
				AppTitleBar.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
			}
			ApplyShellBackground();
			if (_hWnd != 0)
			{
				Win32Window.ClearSystemBorder(_hWnd, dark);
			}
			if (changed)
			{
				(ContentFrame.Content as SendPage)?.RebuildForTheme();
			}
		}
		catch (Exception ex)
		{
			Log("主题切换失败: " + ex.Message);
		}
	}

	private void BuildMenuBar()
	{
		try
		{
			// 这里以前是 `if (AppTitleBar == null) return;` —— 标题栏一换成系统原生，
			// XAML 里那块自绘标题栏就被 Collapsed 了，AppTitleBar 在某些路径上取到 null，
			// 整条菜单栏于是静默消失（菜单没了，用户只能靠右键菜单）。
			// 菜单栏挂在根 Grid 上，本来就跟标题栏没关系，不该拿它当判据。
			if (base.Content is not Grid root)
			{
				Log("菜单栏构建失败: 根元素不是 Grid");
				return;
			}
			MenuBar menu = new MenuBar
			{
				HorizontalAlignment = HorizontalAlignment.Stretch,
				Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent)
			};
			menu.Items.Add(BuildFileMenu());
			menu.Items.Add(BuildDeviceMenu());
			menu.Items.Add(BuildSettingsMenu());
			menu.Items.Add(BuildHelpMenu());
			foreach (UIElement child in root.Children)
			{
				if (!(child is FrameworkElement fe))
				{
					continue;
				}
				int row = Grid.GetRow(fe);
				if (row >= 1)
				{
					Grid.SetRow(fe, row + 1);
				}
			}
			root.RowDefinitions.Insert(1, new RowDefinition
			{
				Height = GridLength.Auto
			});
			Grid.SetRow(menu, 1);
			Grid.SetColumn(menu, 0);
			root.Children.Add(menu);
		}
		catch (Exception ex)
		{
			Log("菜单栏构建失败: " + ex);
		}
	}

	private MenuBarItem BuildFileMenu()
	{
		MenuBarItem item = new MenuBarItem
		{
			Title = "文件"
		};
		item.Items.Add(MenuAction("发送文件…", "\ue8e5", delegate
		{
			(ContentFrame.Content as SendPage)?.PickFilesFromMenu();
		}, "Ctrl+O"));
		item.Items.Add(MenuAction("打开收件目录", "\ue8b7", delegate
		{
			ExplorerWindow.OpenOrFocus(AppSettings.Current.EffectiveReceiveDir);
		}));
		item.Items.Add(new MenuFlyoutSeparator());
		item.Items.Add(MenuAction("退出", "\ue7e8", delegate
		{
			(App.Current as App)?.QuitApp();
		}));
		return item;
	}

	private MenuBarItem BuildDeviceMenu()
	{
		MenuBarItem item = new MenuBarItem
		{
			Title = "设备"
		};
		item.Items.Add(MenuAction("重新扫描设备", "\ue72c", delegate
		{
			(ContentFrame.Content as SendPage)?.ScanFromMenu();
		}));
		item.Items.Add(MenuAction("清除已选接收方", "\ue711", delegate
		{
			(ContentFrame.Content as SendPage)?.ClearTargetFromMenu();
		}));
		item.Items.Add(new MenuFlyoutSeparator());
		item.Items.Add(MenuAction("显示悬浮窗", "\ue8a0", delegate
		{
			App.SetFloatingVisible(!AppSettings.Current.FloatingVisible);
		}));
		return item;
	}

	/// <summary>
	/// 设置菜单只留一个入口。以前「收件目录…」「本机热点…」「打开设置窗口…」三个都跳
	/// 同一个对话框，看着像能分别设置、点进去却一模一样，是菜单冗余最刺眼的地方。
	/// </summary>
	private MenuBarItem BuildSettingsMenu()
	{
		Log("设置菜单: 构建");
		MenuBarItem item = new MenuBarItem
		{
			Title = "设置"
		};
		item.Items.Add(MenuAction("设置…", "\ue713", delegate
		{
			_ = Dialogs.ShowSettingsAsync();
		}, "Ctrl+,"));
		item.Items.Add(new MenuFlyoutSeparator());
		item.Items.Add(MenuAction("开机自动启动", "\ue895", delegate
		{
			try
			{
				bool next = !AutostartService.IsEnabled;
				AutostartService.SetEnabled(next);
				ToastWindow.Push(next ? "已设置开机启动" : "已取消开机启动", next ? "下次登录 Windows 会自动启动到托盘" : "");
			}
			catch (Exception ex)
			{
				ToastWindow.Push("设置失败", ex.Message, isError: true);
			}
		}));
		return item;
	}

	/// <summary>帮助菜单：排障、日志、右键菜单安装状态、关于（含开源协议）。</summary>
	private MenuBarItem BuildHelpMenu()
	{
		MenuBarItem item = new MenuBarItem
		{
			Title = "帮助"
		};
		item.Items.Add(MenuAction("检查连接环境…", "\ue9d9", delegate
		{
			_ = EnvironmentDialog.ShowAsync();
		}));
		item.Items.Add(MenuAction("查看运行日志", "\ue9d9", delegate
		{
			_ = Dialogs.ShowLogAsync();
		}));
		bool menuOk = false;
		try
		{
			menuOk = ContextMenuService.IsInstalled && ContextMenuService.IsCurrent;
		}
		catch
		{
		}
		item.Items.Add(MenuAction(menuOk ? "修复右键菜单" : "安装右键菜单", "\ue7b8", delegate
		{
			try
			{
				ContextMenuService.Install();
				ToastWindow.Push("右键菜单已就绪", "在文件或文件夹上右键即可看到「华为分享」");
			}
			catch (Exception ex)
			{
				ToastWindow.Push("安装失败", ex.Message, isError: true);
			}
		}));
		item.Items.Add(new MenuFlyoutSeparator());
		// 「关于」里已经写了协议摘要与 Required Notice，并带一个「查看许可证全文」按钮，
		// 所以不再单列一条「开源许可与致谢」——两条都指向同一份文字，属于重复。
		item.Items.Add(MenuAction("关于 HuaweiShare", "\ue946", delegate
		{
			ShowAbout();
		}));
		return item;
	}

	private static MenuFlyoutItem MenuAction(string text, string glyph, Action action, string? shortcut = null)
	{
		MenuFlyoutItem menuFlyoutItem = new MenuFlyoutItem
		{
			Text = text,
			Icon = new FontIcon
			{
				Glyph = glyph
			}
		};
		if (!string.IsNullOrEmpty(shortcut))
		{
			// 只写 KeyboardAcceleratorTextOverride 会显示一个按了没反应的快捷键，
			// 所以这里真的挂一个 KeyboardAccelerator 上去。
			//
			// 陷阱：VirtualKey 没有逗号（VK_OEM_COMMA=0xBC 不在 winrt 枚举里）。
			// 用 (VirtualKey)188 造出来的 accelerator 会让 MenuFlyout 一展开就崩在
			// Microsoft.UI.Xaml.dll（0xc000027b，偏移 0x3a7515），表现为点菜单整个程序退出。
			// 所以「设置…」只挂 Ctrl+O 那种合法枚举值，别的只显示文字。
			if (!shortcut.EndsWith("O", StringComparison.Ordinal))
			{
				menuFlyoutItem.KeyboardAcceleratorTextOverride = shortcut;
			}
			else
			{
				Microsoft.UI.Xaml.Input.KeyboardAccelerator accelerator = new Microsoft.UI.Xaml.Input.KeyboardAccelerator
				{
					Key = Windows.System.VirtualKey.O,
					Modifiers = Windows.System.VirtualKeyModifiers.Control
				};
				accelerator.Invoked += delegate
				{
					try
					{
						action();
					}
					catch (Exception ex)
					{
						Log("快捷键失败(" + text + "): " + ex.Message);
					}
				};
				menuFlyoutItem.KeyboardAccelerators.Add(accelerator);
				menuFlyoutItem.KeyboardAcceleratorTextOverride = shortcut;
			}
		}
		menuFlyoutItem.Click += delegate
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				Log("菜单项失败(" + text + "): " + ex.Message);
			}
		};
		return menuFlyoutItem;
	}

	private void ApplyShellBackground()
	{
		try
		{
			LinearGradientBrush brush = Ui.PageGradient(Ui.IsDark());
			if (base.Content is Grid root)
			{
				root.Background = brush;
			}
			if (AppTitleBar != null)
			{
				AppTitleBar.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
			}
			if (Nav != null)
			{
				Nav.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
			}
			// 让系统控件（菜单栏、下拉、对话框）和我们自绘的配色用同一个主题，
			// 否则会出现白底白字。
			if (base.Content is FrameworkElement shell)
			{
				shell.RequestedTheme = (Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light);
			}
			Win32Window.ClearSystemBorder(_hWnd, Ui.IsDark());
			Nav.IsPaneVisible = false;
			Nav.IsPaneToggleButtonVisible = false;
			Nav.IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed;
			Nav.AlwaysShowHeader = false;
			Nav.IsSettingsVisible = false;
			Nav.SelectionChanged -= Nav_SelectionChanged;
		}
		catch (Exception ex)
		{
			Log("顶栏配色失败: " + ex.Message);
		}
	}

	private static Button MakeBarButton(string text, string glyph)
	{
		StackPanel content = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Spacing = 8.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		content.Children.Add(Ui.Icon(glyph, 14.0, Ui.Secondary()));
		content.Children.Add(Ui.Txt(text, 14.0, bold: false));
		return new Button
		{
			Content = content,
			// 系统 ButtonPadding = 11,5,11,6；14px 字号把行高撑到 21，总高正好 32。
			Padding = new Thickness(11.0, 5.0, 11.0, 6.0),
			MinHeight = 32.0,
			CornerRadius = new CornerRadius(Ui.RadiusSmall),
			Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
			BorderThickness = new Thickness(0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
	}

	private void ScheduleDump()
	{
		try
		{
			if (!File.Exists(Path.Combine(Path.GetTempPath(), "hshare-dump.on")))
			{
				return;
			}
			Microsoft.UI.Dispatching.DispatcherQueueTimer? t = base.DispatcherQueue.CreateTimer();
			t.Interval = TimeSpan.FromMilliseconds(1200.0);
			t.Tick += delegate
			{
				t.Stop();
				DumpVisualTree();
			};
			t.Start();
		}
		catch
		{
		}
	}

	private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
	{
	}

	private void CloseButton_Click(object sender, RoutedEventArgs e)
	{
		HideToTray();
	}

	public void DispatchFiles(string[] files)
	{
		DispatchFiles(files, "");
	}

	/// <summary>
	/// 收到「发这些文件」的请求。
	/// <paramref name="target"/> 非空表示右键菜单已经点名了设备，直接发；
	/// 空串则弹窗让用户现场选一台（不再有「已绑定设备」可以回落）。
	/// </summary>
	public void DispatchFiles(string[] files, string target)
	{
		if (files == null || files.Length == 0)
		{
			return;
		}
		Log("DispatchFiles " + files.Length + (string.IsNullOrEmpty(target) ? "" : " → " + target));
		base.DispatcherQueue.TryEnqueue(delegate
		{
			Log("UI 线程收到");
			try
			{
				// 菜单里点的是「用华为分享发送（选择设备）」：不管有没有绑定，都弹选择框。
				if (target == Ipc.PickMarker)
				{
					Log("按菜单要求弹出设备选择框");
					SendPopupWindow.ShowFiles(files);
					return;
				}
				if (!string.IsNullOrEmpty(target) && Ipc.SplitTarget(target, out string ip, out int port))
				{
					// 菜单里点的设备：地址已知，名字等一下从设备列表里补。
					string name = target;
					try
					{
						foreach (DeviceInfo d in DeviceService.ReadLiveDevices())
						{
							if (d.Ip == ip)
							{
								name = d.Name;
								break;
							}
						}
					}
					catch
					{
					}
					Log("菜单指定设备 " + ip + ":" + port + "（" + name + "）");
					DeviceInfo deviceInfo = new DeviceInfo
					{
						Name = name,
						Ip = ip,
						Port = port,
						Kind = DeviceKind.Unknown,
						IsOnline = true,
						Accepts = true
					};
					App.SendFilesToAsync(deviceInfo, files.ToList());
					return;
				}
				// 没有点名设备（普通「发送文件」入口）：每次都弹窗让用户挑一台。
				// 以前这里会回落到「已绑定的设备」，而绑定记的是上次的端口——手机
				// 重开一次华为分享端口就变了，于是文件全打到死端口上，表现是点了
				// 没反应、也不报错。现在不持久化任何目标，一律现场选。
				SendPopupWindow.ShowFiles(files);
				Log("弹窗已调用");
			}
			catch (Exception ex)
			{
				Log("弹窗异常: " + ex);
			}
		});
	}

	private void CenterOnScreen()
	{
		try
		{
			RectInt32 workArea = DisplayArea.GetFromWindowId(base.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
			SizeInt32 size = base.AppWindow.Size;
			int x = workArea.X + (workArea.Width - size.Width) / 2;
			int y = workArea.Y + (workArea.Height - size.Height) / 2;
			base.AppWindow.Move(new PointInt32(x, y));
		}
		catch
		{
		}
	}

	public void HideToTray()
	{
		try
		{
			base.AppWindow.Hide();
		}
		catch
		{
		}
	}

	public void ShowFromTray()
	{
		try
		{
			base.AppWindow.Show();
			base.AppWindow.MoveInZOrderAtTop();
			Activate();
		}
		catch
		{
		}
	}

	public async void ShowAbout()
	{
		try
		{
			// 关于窗口要能从托盘直接打开（此时主窗口可能是隐藏的），
			// 没有 XamlRoot 就撑不起 ContentDialog，所以先亮一下主窗口。
			ShowFromTray();
			await Task.Yield();
			await Dialogs.ShowAboutAsync();
		}
		catch (Exception ex)
		{
			Log("关于窗口异常: " + ex);
		}
	}

	/// <summary>界面日志文件（设置 → 查看运行日志 直接读它）。</summary>
	public static string LogPath
	{
		get
		{
			return Path.Combine(Path.GetTempPath(), "hshare-ui.log");
		}
	}

	internal static void Log(string text)
	{
		try
		{
			File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss.fff}] {text}\r\n");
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
			Uri resourceLocator = new Uri("ms-appx:///MainWindow.xaml");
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
			Nav = target.As<NavigationView>();
			Nav.SelectionChanged += Nav_SelectionChanged;
			break;
		case 4:
			ContentFrame = target.As<Frame>();
			break;
		case 5:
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
		return null;
	}
}













