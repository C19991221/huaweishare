using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using HuaweiShare.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace HuaweiShare;

internal static class Dialogs
{
	public static async Task ShowAsync(string title, string body, string close = "好")
	{
		try
		{
			ContentDialog contentDialog = new ContentDialog
			{
				Title = title,
				Content = new TextBlock
				{
					Text = body,
					TextWrapping = TextWrapping.Wrap,
					// 对话框正文就是系统的 Body 档：14px / 20 行高。
					// 之前写 13 不在排版阶梯上，小屏会显挤。
					FontSize = 14.0,
					LineHeight = 20.0,
					LineStackingStrategy = LineStackingStrategy.BlockLineHeight
				},
				CloseButtonText = close,
				XamlRoot = Root(),
				RequestedTheme = Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light
			};
			await contentDialog.ShowAsync();
		}
		catch (Exception ex)
		{
			ToastWindow.Push(title, ex.Message, isError: true);
		}
	}

	/// <summary>
	/// 「帮助 → 关于」。要把开源出处、协议义务和免责写清楚：
	/// 这不是可选项 —— PolyForm Noncommercial 1.0.0 要求任何分发都随附
	/// Required Notice 与协议全文，所以仓库地址和商用授权方式必须出现在用户看得见的地方。
	/// </summary>
	public static async Task ShowAboutAsync()
	{
		try
		{
			string version = "0.1.0";
			try
			{
				nint num = EngineApi.hse_version();
				if (num != IntPtr.Zero)
				{
					version = version + " · 引擎 " + Marshal.PtrToStringUTF8(num);
				}
			}
			catch
			{
			}
			StackPanel panel = new StackPanel
			{
				Spacing = 12.0,
				Width = 460.0
			};
			StackPanel head = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 12.0
			};
			Border logo = Ui.Badge("\ue72d", 40.0, 20.0);
			logo.CornerRadius = new CornerRadius(Ui.Radius);
			head.Children.Add(logo);
			StackPanel titles = new StackPanel
			{
				Spacing = 2.0,
				VerticalAlignment = VerticalAlignment.Center
			};
			titles.Children.Add(Ui.Txt("HuaweiShare", 16.0, bold: true));
			titles.Children.Add(Ui.Txt("版本 " + version, 12.0, bold: false, Ui.Secondary()));
			head.Children.Add(titles);
			panel.Children.Add(head);
			panel.Children.Add(Divider());
			panel.Children.Add(Row("设备名", AppSettings.Current.EffectiveDeviceName));
			panel.Children.Add(Row("本机地址", ReadAddr()));
			panel.Children.Add(Row("收件目录", ReadDest()));
			panel.Children.Add(Divider());

			panel.Children.Add(Ui.Txt("开源与许可", 13.0, bold: true));
			TextBlock lic = Ui.Txt(
				"本软件的协议层（HuaweiShare 设备发现与传输）基于开源项目 HiShare 实现。\n"
				+ "上游项目：https://github.com/SoulLinkIly/HiShare\n"
				+ "许可协议：PolyForm Noncommercial License 1.0.0\n"
				+ "Required Notice: Copyright (c) 2026 LCH (https://github.com/SoulLinkIly/HiShare)\n\n"
				+ "个人、家庭、学习、研究、教育、慈善与政府使用免费；\n"
				+ "公司内部使用、随硬件分发、预装、SaaS、为客户交付、收费支持等商业用途需另行取得商业授权。\n"
				+ "分发本软件时必须随附上述 Required Notice 与许可证全文。",
				11.5, bold: false, Ui.Secondary());
			panel.Children.Add(lic);
			// 「关于」只放摘要；全文（含第三方组件清单与可复制的 Required Notice）在这里一键展开，
			// 不再单独占一条菜单项。
			// 注意：ContentDialog 同一时间只能开一个，所以必须先 Hide 当前对话框再开下一个。
			ContentDialog? aboutDialog = null;
			panel.Children.Add(LinkAction("查看许可证全文与第三方组件", delegate
			{
				aboutDialog?.Hide();
				_ = ShowLicensesAsync();
			}));
			panel.Children.Add(Hyperlink("打开上游项目主页", "https://github.com/SoulLinkIly/HiShare"));
			panel.Children.Add(Divider());
			panel.Children.Add(Ui.Txt("声明", 13.0, bold: true));
			panel.Children.Add(Ui.Txt(
				"本软件是独立的第三方互操作性实现，与华为、荣耀、苹果公司均无隶属、赞助或背书关系。\n"
				+ "华为、鸿蒙、HarmonyOS、iPhone、iPad 等名称与商标归各自权利人所有。\n"
				+ "软件按「现状」提供，不对适用性或数据安全作任何担保。",
				11.5, bold: false, Ui.Secondary()));

			ContentDialog dialog = new ContentDialog
			{
				Title = "关于 HuaweiShare",
				Content = new ScrollViewer
				{
					Content = panel,
					MaxHeight = 460.0,
					VerticalScrollBarVisibility = ScrollBarVisibility.Auto
				},
				CloseButtonText = "关闭",
				XamlRoot = Root(),
				RequestedTheme = Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light
			};
			aboutDialog = dialog;
			await dialog.ShowAsync();
		}
		catch (Exception ex)
		{
			ToastWindow.Push("关于", ex.Message, isError: true);
		}
	}

	/// <summary>
	/// 「帮助 → 开源许可与致谢」。协议正文太长，单独给一页可复制的纯文本，
	/// 用户要分发这个软件时可以直接把这里的 Required Notice 抄走。
	/// </summary>
	public static async Task ShowLicensesAsync()
	{
		try
		{
			string text = "HuaweiShare 0.1.0 开源许可说明\n"
				+ "=====================================\n\n"
				+ "一、协议层（设备发现 / 传输 / 加密）\n"
				+ "-------------------------------------\n"
				+ "本项目参考并使用了 HiShare 的协议实现思路与公开的互操作性资料。\n"
				+ "上游项目：https://github.com/SoulLinkIly/HiShare\n"
				+ "许可协议：PolyForm Noncommercial License 1.0.0\n"
				+ "Required Notice: Copyright (c) 2026 LCH (https://github.com/SoulLinkIly/HiShare)\n\n"
				+ "根据该许可：\n"
				+ "  · 允许个人、家庭、学习、研究、教育、慈善机构与政府机构免费使用。\n"
				+ "  · 任何形式的分发都必须随附上面这行 Required Notice 以及许可证全文。\n"
				+ "  · 不得转授权（sublicense）。\n"
				+ "  · 商业用途需另行取得授权：公司内部使用、随硬件产品分发、预装、\n"
				+ "    SaaS/托管服务、为客户定制交付、收费支持等，均须联系上游作者。\n"
				+ "  · 软件按「现状」提供，不附带任何明示或默示担保。\n\n"
				+ "二、第三方组件\n"
				+ "-------------------------------------\n"
				+ "传输引擎（hsharengine）使用 Rust 生态组件，均为 MIT 或 Apache-2.0：\n"
				+ "  aes 0.8.4 · base64 0.22.1 · const-oid 0.9.6 · der 0.7.10 ·\n"
				+ "  getrandom · hashbrown · 以及 Windows App SDK / WinUI 3 运行时。\n"
				+ "各组件版权归其各自作者所有，遵循各自许可证。\n\n"
				+ "三、商标声明\n"
				+ "-------------------------------------\n"
				+ "华为、荣耀、鸿蒙、HarmonyOS、iPhone、iPad 等名称与标识是其各自\n"
				+ "权利人的商标或注册商标。本软件是独立的第三方互操作性实现，\n"
				+ "与上述公司不存在隶属、赞助、授权或背书关系。\n\n"
				+ "四、隐私\n"
				+ "-------------------------------------\n"
				+ "本软件不连接任何自建服务器，设备发现与文件传输全部在同一局域网内\n"
				+ "点对点完成。除用户主动发送的文件外，不上传任何数据。\n";
			TextBox box = new TextBox
			{
				Text = text,
				IsReadOnly = true,
				AcceptsReturn = true,
				TextWrapping = TextWrapping.Wrap,
				// Win11 系统等宽字体是 Cascadia Mono，Consolas 在 LTSC / 精简版上
				// 是可选组件，缺了会退回比例字体、整段排版错位。
				FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New"),
				FontSize = 12.0,
				// 别钉死物理宽高：ContentDialog 会按屏幕和 DPI 自己算，
				// 写死 620x430 在 125% 屏上会顶出对话框。
				MinWidth = 480.0,
				MinHeight = 320.0,
				MaxHeight = 400.0
			};
			ContentDialog dialog = new ContentDialog
			{
				Title = "开源许可与致谢",
				Content = box,
				CloseButtonText = "关闭",
				XamlRoot = Root(),
				RequestedTheme = Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light
			};
			await dialog.ShowAsync();
		}
		catch (Exception ex)
		{
			ToastWindow.Push("开源许可", ex.Message, isError: true);
		}
	}

	private static string ReadAddr()
	{
		try
		{
			return EngineApi.ReadString(EngineApi.hse_local_address());
		}
		catch
		{
			return "（未启动）";
		}
	}

	private static string ReadDest()
	{
		try
		{
			string text = EngineApi.ReadString(EngineApi.hse_current_dest());
			return string.IsNullOrWhiteSpace(text) ? AppSettings.Current.EffectiveReceiveDir : text;
		}
		catch
		{
			return AppSettings.Current.EffectiveReceiveDir;
		}
	}

	private static Grid Row(string label, string value)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 10.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(76.0)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		grid.Children.Add(Ui.Txt(label, 12.0, bold: false, Ui.Secondary()));
		TextBlock textBlock = Ui.Ellipsis(value, 12.0, Ui.Text());
		Grid.SetColumn(textBlock, 1);
		grid.Children.Add(textBlock);
		return grid;
	}

	private static HyperlinkButton Hyperlink(string text, string url)
	{
		HyperlinkButton button = new HyperlinkButton
		{
			Content = text,
			Padding = new Thickness(0.0, 2.0, 0.0, 2.0),
			HorizontalAlignment = HorizontalAlignment.Left
		};
		button.Click += delegate
		{
			try
			{
				System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
				{
					FileName = url,
					UseShellExecute = true
				});
			}
			catch (Exception ex)
			{
				ToastWindow.Push("打不开链接", ex.Message, isError: true);
			}
		};
		return button;
	}

	/// <summary>看起来像超链接、但点开的是本程序里的另一个对话框。</summary>
	private static HyperlinkButton LinkAction(string text, Action action)
	{
		HyperlinkButton button = new HyperlinkButton
		{
			Content = text,
			Padding = new Thickness(0.0, 2.0, 0.0, 2.0),
			HorizontalAlignment = HorizontalAlignment.Left
		};
		button.Click += delegate
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				ToastWindow.Push("打开失败", ex.Message, isError: true);
			}
		};
		return button;
	}

	/// <summary>内置的运行日志（不再让用户去翻文件）。</summary>
	public static async Task ShowLogAsync()
	{
		try
		{
			string path = MainWindow.LogPath;
			string text = "";
			try
			{
				if (System.IO.File.Exists(path))
				{
					string all = System.IO.File.ReadAllText(path);
					text = all.Length > 20000 ? all.Substring(all.Length - 20000) : all;
				}
			}
			catch (Exception ex)
			{
				text = "读日志失败: " + ex.Message;
			}
			if (string.IsNullOrWhiteSpace(text))
			{
				text = "（还没有日志）";
			}
			TextBox box = new TextBox
			{
				Text = text,
				IsReadOnly = true,
				AcceptsReturn = true,
				TextWrapping = TextWrapping.NoWrap,
				FontFamily = new FontFamily("Cascadia Mono, Consolas, Courier New"),
				FontSize = 12.0,
				MinWidth = 560.0,
				MinHeight = 320.0,
				MaxHeight = 400.0,
				HorizontalAlignment = HorizontalAlignment.Stretch,
				VerticalAlignment = VerticalAlignment.Stretch,
			};
			ContentDialog dialog = new ContentDialog
			{
				Title = "运行日志",
				Content = box,
				CloseButtonText = "关闭",
				XamlRoot = Root(),
				RequestedTheme = Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light
			};
			await dialog.ShowAsync();
		}
		catch (Exception ex)
		{
			ToastWindow.Push("日志", ex.Message, isError: true);
		}
	}

	public static async Task ShowSettingsAsync()
	{
		MainWindow.Log("设置窗口: 进入");
		AppSettings s = AppSettings.Current;
		StackPanel stackPanel = new StackPanel
		{
			Spacing = 14.0,
			Width = 420.0
		};
		stackPanel.Children.Add(Ui.Txt("本机在手机上显示的名字", 12.5, bold: true));
		TextBox nameBox = new TextBox
		{
			PlaceholderText = "留空则使用 Windows 计算机名",
			Text = s.DeviceName
		};
		stackPanel.Children.Add(nameBox);
		stackPanel.Children.Add(Divider());
		ToggleSwitch floatSwitch = new ToggleSwitch
		{
			IsOn = s.FloatingVisible,
			OnContent = "显示悬浮窗（拖文件进去直接发给绑定设备）",
			OffContent = "不显示悬浮窗"
		};
		stackPanel.Children.Add(floatSwitch);
		stackPanel.Children.Add(Divider());
		ToggleSwitch autoSwitch = new ToggleSwitch
		{
			IsOn = ReadAutoAccept(),
			OnContent = "自动接收（手机发来不弹确认框）",
			OffContent = "接收前先确认"
		};
		stackPanel.Children.Add(autoSwitch);
		stackPanel.Children.Add(Divider());
		Grid dirGrid = new Grid
		{
			ColumnSpacing = 8.0
		};
		dirGrid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(1.0, GridUnitType.Star)
		});
		dirGrid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = GridLength.Auto
		});
		StackPanel dirStack = new StackPanel
		{
			Spacing = 2.0
		};
		dirStack.Children.Add(Ui.Txt("收件目录", 12.5, bold: true));
		TextBlock dirText = Ui.Ellipsis(s.EffectiveReceiveDir, 11.5, Ui.Secondary());
		dirStack.Children.Add(dirText);
		dirGrid.Children.Add(dirStack);
		Button dirButton = new Button
		{
			Content = "更改",
			CornerRadius = new CornerRadius(Ui.Radius),
			VerticalAlignment = VerticalAlignment.Center
		};
		dirButton.Click += async delegate
		{
			try
			{
				Windows.Storage.Pickers.FolderPicker folderPicker = new Windows.Storage.Pickers.FolderPicker();
				WinRT.Interop.InitializeWithWindow.Initialize(folderPicker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));
				folderPicker.SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.Downloads;
				Windows.Storage.StorageFolder storageFolder = await folderPicker.PickSingleFolderAsync();
				if (storageFolder != null)
				{
					s.ReceiveDir = storageFolder.Path;
					s.Save();
					dirText.Text = storageFolder.Path;
					ReceiveWatcher.Instance.Rewatch();
					await ReceiverService.RestartAsync(storageFolder.Path, s.EffectiveDeviceName, ReceiverService.DefaultPort);
					ToastWindow.Push("收件目录已更新", storageFolder.Path);
				}
			}
			catch (Exception ex)
			{
				ToastWindow.Push("更改目录失败", ex.Message, isError: true);
			}
		};
		Grid.SetColumn(dirButton, 1);
		dirGrid.Children.Add(dirButton);
		stackPanel.Children.Add(dirGrid);
		stackPanel.Children.Add(Divider());
		ToggleSwitch openSwitch = new ToggleSwitch
		{
			IsOn = s.OpenFolderAfterReceive,
			OnContent = "收到文件后自动打开文件夹",
			OffContent = "收到文件后不打开文件夹"
		};
		stackPanel.Children.Add(openSwitch);
		stackPanel.Children.Add(Divider());
		ToggleSwitch clipSwitch = new ToggleSwitch
		{
			IsOn = s.ClipboardToFile,
			OnContent = "手机发来的文字同时存一份 .txt 到收件目录",
			OffContent = "文字只进剪贴板，不存文件"
		};
		stackPanel.Children.Add(clipSwitch);
		stackPanel.Children.Add(Divider());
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
		StackPanel stackPanel2 = new StackPanel
		{
			Spacing = 2.0
		};
		stackPanel2.Children.Add(Ui.Txt("右键菜单（资源管理器）", 12.5, bold: true));
		bool installed = false;
		try
		{
			installed = ContextMenuService.IsInstalled;
		}
		catch
		{
		}
		stackPanel2.Children.Add(Ui.Txt(installed ? "已安装" : "未安装", 11.5, bold: false, Ui.Secondary()));
		grid.Children.Add(stackPanel2);
		Button menuButton = new Button
		{
			Content = installed ? "修复" : "安装",
			CornerRadius = new CornerRadius(Ui.Radius),
			VerticalAlignment = VerticalAlignment.Center
		};
		menuButton.Click += delegate
		{
			try
			{
				ContextMenuService.Install();
				ToastWindow.Push("右键菜单已安装", "在文件上右键即可看到「发送到华为设备」");
			}
			catch (Exception ex)
			{
				ToastWindow.Push("安装失败", ex.Message, isError: true);
			}
		};
		Grid.SetColumn(menuButton, 1);
		grid.Children.Add(menuButton);
		stackPanel.Children.Add(grid);
		stackPanel.Children.Add(Divider());
		ToggleSwitch startupSwitch = new ToggleSwitch
		{
			IsOn = AutostartService.IsEnabled,
			OnContent = "开机自动启动（静默启动到托盘）",
			OffContent = "不开机启动"
		};
		startupSwitch.Toggled += delegate
		{
			try
			{
				AutostartService.SetEnabled(startupSwitch.IsOn);
			}
			catch (Exception ex)
			{
				ToastWindow.Push("设置开机启动失败", ex.Message, isError: true);
			}
		};
		stackPanel.Children.Add(startupSwitch);
		stackPanel.Children.Add(Divider());

		// —— 热点：名字和密码都能改 ——
		stackPanel.Children.Add(Ui.Txt("本机热点（没网也能传）", 12.5, bold: true));
		stackPanel.Children.Add(Ui.Txt("手机连上这台电脑发出的 Wi-Fi 即可收发，不需要路由器。", 11.5, bold: false, Ui.Secondary()));
		TextBox ssidBox = new TextBox
		{
			Header = "热点名称",
			PlaceholderText = "留空自动生成",
			Text = s.HotspotSsid,
			MaxLength = 32
		};
		stackPanel.Children.Add(ssidBox);
		TextBox passBox = new TextBox
		{
			Header = "热点密码（8-63 位）",
			PlaceholderText = "留空自动生成",
			Text = s.HotspotPassphrase,
			MaxLength = 63
		};
		stackPanel.Children.Add(passBox);
		Button randButton = new Button
		{
			Content = "随机生成一个密码",
			CornerRadius = new CornerRadius(Ui.Radius),
			HorizontalAlignment = HorizontalAlignment.Left
		};
		randButton.Click += delegate
		{
			passBox.Text = HotspotService.RandomPassphrase();
		};
		stackPanel.Children.Add(randButton);

		ContentDialog dialog = new ContentDialog
		{
			Title = "设置",
			Content = new ScrollViewer
			{
				Content = stackPanel,
				MaxHeight = 460.0,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto
			},
			PrimaryButtonText = "保存",
			CloseButtonText = "取消",
			DefaultButton = ContentDialogButton.Primary,
			XamlRoot = Root(),
			RequestedTheme = Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light
		};
		ContentDialogResult result;
		try
		{
			result = await dialog.ShowAsync();
		}
		catch (Exception ex)
		{
			ToastWindow.Push("打开设置失败", ex.Message, isError: true);
			return;
		}
		if (result != ContentDialogResult.Primary)
		{
			return;
		}
		string text = (nameBox.Text ?? "").Trim();
		bool nameChanged = !string.Equals(text, s.DeviceName, StringComparison.Ordinal);
		s.DeviceName = text;
		s.FloatingVisible = floatSwitch.IsOn;
		s.OpenFolderAfterReceive = openSwitch.IsOn;
		s.ClipboardToFile = clipSwitch.IsOn;
		string newSsid = (ssidBox.Text ?? "").Trim();
		string newPass = (passBox.Text ?? "").Trim();
		bool hotspotChanged = !string.Equals(newSsid, s.HotspotSsid, StringComparison.Ordinal) || !string.Equals(newPass, s.HotspotPassphrase, StringComparison.Ordinal);
		if (newPass.Length > 0 && (newPass.Length < 8 || newPass.Length > 63))
		{
			ToastWindow.Push("热点密码不合法", "长度需要在 8 到 63 位之间", isError: true);
			return;
		}
		s.HotspotSsid = newSsid;
		s.HotspotPassphrase = newPass;
		s.Save();
		try
		{
			EngineApi.hse_set_auto_accept(autoSwitch.IsOn ? 1 : 0);
			s.AutoAccept = autoSwitch.IsOn;
			s.Save();
		}
		catch
		{
		}
		App.SetFloatingVisible(floatSwitch.IsOn);
		if (nameChanged)
		{
			// 引擎的发现线程在每个进程里只会启动一次，设备名在第一次 hse_start_service
			// 时就被固定死了：之后 hse_stop_service + hse_start_service 即使返回 0，
			// 也不会重新打印「UDP 广播已启动，设备名 X」——实测只有新进程才会。
			// 所以改完名字只能重启自己，新进程读设置里的新名字重新开始广播。
			RestartForRename(s.EffectiveDeviceName);
		}
		else
		{
			ToastWindow.Push("设置已保存", "");
		}
		if (hotspotChanged)
		{
			try
			{
				bool wasOn = HotspotService.Snapshot().Running;
				if (wasOn)
				{
					await HotspotService.StopAsync();
					await HotspotService.StartAsync(s.EffectiveHotspotSsid, s.EffectiveHotspotPassphrase);
					ToastWindow.Push("热点已按新密码重启", "连上 " + s.EffectiveHotspotSsid + " 用的就是这个密码");
				}
				else
				{
					ToastWindow.Push("热点设置已保存", "下次开热点时生效");
				}
			}
			catch (Exception ex)
			{
				ToastWindow.Push("热点重启失败", ex.Message, isError: true);
			}
		}
	}

	private static bool ReadAutoAccept()
	{
		try
		{
			return EngineApi.hse_auto_accept() != 0;
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// 改名后重启自己，让新的设备名立刻在局域网里生效。
	///
	/// 关键点：先把设置写盘（调用方已经 s.Save()），再起新进程，最后退出当前进程。
	/// 新进程带 <see cref="Program.RestartArgument"/>，会在 Program.Main 里等到
	/// 单实例锁释放后再接管，所以不会出现「新进程被旧进程挡回去」的情况。
	/// </summary>
	private static void RestartForRename(string newName)
	{
		try
		{
			string exe = System.IO.Path.Combine(AppContext.BaseDirectory, "HuaweiShare.exe");
			if (!System.IO.File.Exists(exe))
			{
				// 兜底：找不到 apphost，就用当前进程的映像路径。
				exe = Environment.ProcessPath ?? exe;
			}
			System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo
			{
				FileName = exe,
				Arguments = Program.RestartArgument
			};
			// 走 ShellExecute 才能在用户原先的工作目录/权限下起进程。
			startInfo.UseShellExecute = true;
			System.Diagnostics.Process.Start(startInfo);
			// 走 QuitApp：它会先停 IPC、悬浮窗、接收服务，再退出进程，
			// 端口 5684 才能立刻腾给新进程（引擎释放端口有约 200ms 延迟）。
			(Application.Current as App)?.QuitApp();
		}
		catch (Exception ex)
		{
			// 起不来不能骗用户说改好了：老实说明当前进程里的名字还是旧的。
			ToastWindow.Push("设备名已保存，但自动重启失败", "请手动退出再打开一次 HuaweiShare。原因：" + ex.Message, isError: true);
		}
	}
	private static Border Divider()
	{
		return new Border
		{
			Height = 1.0,
			Background = Ui.Stroke(),
			Margin = new Thickness(0.0, -4.0, 0.0, -4.0)
		};
	}

	private static XamlRoot? Root()
	{
		try
		{
			MainWindow? mainWindow = App.MainWindowWindow;
			if (mainWindow?.Content is FrameworkElement frameworkElement)
			{
				return frameworkElement.XamlRoot;
			}
		}
		catch
		{
		}
		return null;
	}
}


