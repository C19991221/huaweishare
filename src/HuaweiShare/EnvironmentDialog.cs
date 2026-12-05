using System;
using System.Collections.Generic;
using System.Text;
using HuaweiShare.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace HuaweiShare;

/// <summary>
/// 「检查环境」的结果窗口：列出每项检查、能修的给一个「一键修复」。
///
/// 用户在手机上连不上电脑时，最没耐心去翻日志、加防火墙规则，
/// 所以这里把「诊断 → 修复 → 复检」串成一次点击。
/// </summary>
internal static class EnvironmentDialog
{
	public static async System.Threading.Tasks.Task ShowAsync()
	{
		List<CheckItem> items = new List<CheckItem>();
		try
		{
			await System.Threading.Tasks.Task.Run(delegate
			{
				items = EnvironmentCheckService.Run();
			});
		}
		catch (Exception ex)
		{
			ToastWindow.Push("环境检查失败", ex.Message, isError: true);
			return;
		}
		await ShowResultAsync(items);
	}

	private static async System.Threading.Tasks.Task ShowResultAsync(List<CheckItem> items)
	{
		StackPanel root = new StackPanel
		{
			Spacing = 10.0,
			Width = 520.0
		};
		int bad = 0;
		List<CheckItem> fixables = new List<CheckItem>();
		foreach (CheckItem item in items)
		{
			if (!item.Ok)
			{
				bad++;
				if (item.Fixable && item.Fix != null)
				{
					fixables.Add(item);
				}
			}
			Grid row = new Grid
			{
				ColumnSpacing = 8.0
			};
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.0, GridUnitType.Star) });
			FontIcon icon = new FontIcon
			{
				Glyph = item.Ok ? "\ue73e" : "\ue7ba",
				FontSize = 16.0,
				Foreground = item.Ok ? Ui.Accent() : Ui.Critical(),
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
			};
			row.Children.Add(icon);
			StackPanel text = new StackPanel
			{
				Spacing = 2.0
			};
			text.Children.Add(Ui.Txt(item.Name, 13.0, bold: true));
			TextBlock detail = Ui.Txt(item.Detail, 11.5, bold: false, Ui.Secondary());
			detail.TextWrapping = TextWrapping.Wrap;
			text.Children.Add(detail);
			Grid.SetColumn(text, 1);
			row.Children.Add(text);
			root.Children.Add(row);
		}

		StackPanel content = new StackPanel
		{
			Spacing = 12.0
		};
		if (bad == 0)
		{
			TextBlock ok = Ui.Txt("全部正常，手机应该能正常连上。", 13.0, bold: false, Ui.Accent());
			ok.TextWrapping = TextWrapping.Wrap;
			content.Children.Add(ok);
		}
		else
		{
			TextBlock warn = Ui.Txt("发现 " + bad + " 个问题。红叉项若带「一键修复」，点下面的按钮就能自动修。", 12.5);
			warn.TextWrapping = TextWrapping.Wrap;
			content.Children.Add(warn);
		}
		content.Children.Add(new ScrollViewer
		{
			Content = root,
			MaxHeight = 420.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		});

		ContentDialog dialog = new ContentDialog
		{
			Title = "检查环境",
			Content = content,
			PrimaryButtonText = fixables.Count != 0 ? ("一键修复（" + fixables.Count + " 项）") : "重新检查",
			CloseButtonText = "关闭",
			DefaultButton = fixables.Count != 0 ? ContentDialogButton.Primary : ContentDialogButton.Close,
			XamlRoot = Root(),
			RequestedTheme = Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light
		};
		ContentDialogResult result = await dialog.ShowAsync();
		if (result != ContentDialogResult.Primary)
		{
			return;
		}
		if (fixables.Count == 0)
		{
			await ShowAsync();
			return;
		}
		// 逐项修，把失败原因收集起来，最后统一回显。
		StringBuilder failed = new StringBuilder();
		foreach (CheckItem item in fixables)
		{
			string? error = null;
			try
			{
				error = await System.Threading.Tasks.Task.Run(() => item.Fix!());
			}
			catch (Exception ex)
			{
				error = ex.Message;
			}
			if (!string.IsNullOrEmpty(error))
			{
				failed.Append("· ").Append(item.Name).Append("：").Append(error!.Trim()).Append('\n');
			}
		}
		if (failed.Length != 0)
		{
			await Dialogs.ShowAsync("部分修复没成功", failed.ToString().TrimEnd('\n'));
			return;
		}
		ToastWindow.Push("修复完成", "正在重新检查…");
		// 给引擎一点时间起来（端口释放约 200ms，服务启动有重试）。
		await System.Threading.Tasks.Task.Delay(1500);
		await ShowAsync();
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
