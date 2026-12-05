using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;

namespace HuaweiShare;

/// <summary>
/// 界面基元。深浅色一律自己按 Ui.IsDark() 显式给色值，
/// 不查 Application.Resources —— 那一查永远拿到浅色主题的资源字典，
/// 系统切到深色时界面就会半白半黑。
/// </summary>
internal static class Ui
{
	private static bool? _dark;

	// —— 设计令牌 ——
	// 全部对齐 Windows 11 / Win10 系统应用的 Fluent 规范：
	// 8px 圆角、12.5/14 的字号阶梯、Segoe UI Variable 字体、1px 半透明描边。
	// 之前散落在各个文件里的 4/6/7/9/10/11/12/13 这些圆角值就是「看着不像系统应用」的根源。

	/// <summary>卡片圆角。</summary>
	public const double Radius = 8.0;

	/// <summary>小控件（按钮、输入框旁的小块）圆角。</summary>
	public const double RadiusSmall = 4.0;

	/// <summary>页面外边距。</summary>
	public const double PagePad = 24.0;

	/// <summary>系统界面字体。交给 WinUI 自己挑：
	/// XamlAutoFontFamily 会按语言和字号自动在 Segoe UI Variable 的
	/// Display / Text / Small 三个光学尺寸档之间切换，Win10 上自动退到 Segoe UI。
	/// 之前手写 "Segoe UI Variable Text, Segoe UI" 把光学档钉死在 Text，
	/// 20px 的标题也被当成小字排，看起来比系统标题「胖」。</summary>
	public static FontFamily Font()
	{
		return FontFamily.XamlAutoFontFamily;
	}

	/// <summary>
	/// 把任意字号吸附到 Windows 排版阶梯上。
	/// 官方 type ramp 只有 12(Caption) / 14(Body) / 20(Subtitle) / 28(Title) 这几档，
	/// 之前代码里散着 8.5 / 10.5 / 11.5 / 12.5 / 13.5 这些半档值：
	/// 在 125% / 150% 缩放下会被舍入到半像素，正是「换台电脑就发虚」的来源。
	/// </summary>
	public static double Snap(double size)
	{
		if (size < 12.5)
		{
			// 官方可读性下限就是 12px（Caption），再小在 125% 缩放下必糊。
			return 12.0;
		}
		if (size < 16.0)
		{
			return 14.0;
		}
		if (size < 19.0)
		{
			return 18.0;
		}
		if (size < 24.0)
		{
			return 20.0;
		}
		return 28.0;
	}

	public static bool IsDark()
	{
		if (_dark.HasValue)
		{
			return _dark.Value;
		}
		try
		{
			return (Application.Current?.RequestedTheme ?? ApplicationTheme.Light) == ApplicationTheme.Dark;
		}
		catch
		{
			return false;
		}
	}

	/// <summary>由主窗口在启动 / 系统主题变化时写入真实主题。</summary>
	public static void SetDark(bool dark)
	{
		_dark = dark;
		// 强调色在深色下要提亮，缓存必须跟着主题一起失效。
		_accent = null;
	}

	public static Color Need(bool dark, Color lightColor, Color darkColor)
	{
		return dark ? darkColor : lightColor;
	}

	/// <summary>兼容旧调用点：优先查主题资源，查不到用给出的回退色。</summary>
	public static Brush B(string key, Color fallback)
	{
		try
		{
			if (Application.Current?.Resources[key] is Brush brush)
			{
				return brush;
			}
		}
		catch
		{
		}
		return new SolidColorBrush(IsDark() ? LightenIfNeeded(fallback) : fallback);
	}

	/// <summary>回退色是按浅色定的；深色主题下要反过来，否则会白底白字。</summary>
	private static Color LightenIfNeeded(Color color)
	{
		if (!IsDark())
		{
			return color;
		}
		// 浅色底的（亮度高）在深色下压暗；深色字的提亮。
		int luma = (color.R * 299 + color.G * 587 + color.B * 114) / 1000;
		if (luma > 160)
		{
			return Color.FromArgb(color.A, 44, 44, 44);
		}
		if (luma < 96)
		{
			return Color.FromArgb(color.A, 240, 240, 240);
		}
		return color;
	}

	private static Color C(byte r, byte g, byte b, byte a = 255)
	{
		return Color.FromArgb(a, r, g, b);
	}

	/// <summary>页面底色：和「设置」「资源管理器」一样的窗口背景。</summary>
	public static Brush Page()
	{
		return new SolidColorBrush(IsDark() ? C(32, 32, 32) : C(243, 243, 243));
	}

	/// <summary>卡片底色。</summary>
	public static Brush Card()
	{
		return new SolidColorBrush(IsDark() ? C(44, 44, 44, 255) : C(255, 255, 255, 255));
	}

	/// <summary>次级背景（工具条、列表行、输入框旁）。</summary>
	public static Brush Layer()
	{
		return new SolidColorBrush(IsDark() ? C(58, 58, 58) : C(249, 249, 249));
	}

	public static Brush CardStroke()
	{
		return new SolidColorBrush(IsDark() ? C(255, 255, 255, 24) : C(0, 0, 0, 18));
	}

	// 旧名字，别的文件里还在用
	public static Brush Stroke()
	{
		return CardStroke();
	}

	public static Brush Text()
	{
		return new SolidColorBrush(IsDark() ? C(255, 255, 255) : C(26, 26, 26));
	}

	public static Brush Secondary()
	{
		return new SolidColorBrush(IsDark() ? C(200, 200, 200) : C(96, 96, 96));
	}

	/// <summary>错误 / 失败状态的系统色（SystemFillColorCritical）。
	/// 之前直接用了 OrangeRed，在深色底上刺眼、和系统信息条的红色也不一致。</summary>
	public static Brush Critical()
	{
		return new SolidColorBrush(IsDark() ? C(255, 153, 164) : C(196, 43, 28));
	}

	/// <summary>成功 / 正常状态的系统色（SystemFillColorSuccess）。</summary>
	public static Brush Success()
	{
		return new SolidColorBrush(IsDark() ? C(108, 203, 95) : C(15, 123, 15));
	}

	/// <summary>
	/// 系统强调色。写死的 0,95,184 是 Windows 10 的默认值，
	/// 但用户改过「个性化 → 颜色 → 强调色」之后，原生控件（按钮、开关、进度条）
	/// 都会变成新颜色，只有我们画的药丸、徽标、强调文字还是老蓝，一眼就看出来不是系统应用。
	/// 这里直接读注册表里的 ABGR 值，和 UISettings.GetColorValue 同源。
	/// </summary>
	private static Color? _accent;

	private static Color AccentColor()
	{
		if (_accent.HasValue)
		{
			return _accent.Value;
		}
		Color fallback = IsDark() ? C(76, 194, 255) : C(0, 95, 184);
		try
		{
			// AccentColor 是 0xAABBGGRR（注意是 ABGR，不是 ARGB）。
			object? raw = Microsoft.Win32.Registry.GetValue(
				"HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent",
				"AccentColorMenu", null);
			if (raw is int packed)
			{
				byte r = (byte)(packed & 0xFF);
				byte g = (byte)((packed >> 8) & 0xFF);
				byte b = (byte)((packed >> 16) & 0xFF);
				// 强调色本身是给浅色底设计的，深色主题下要提亮，否则在 32,32,32 上糊成一团。
				Color c = Color.FromArgb(255, r, g, b);
				if (IsDark())
				{
					c = Color.FromArgb(255,
						(byte)Math.Min(255, (r * 6 + 255 * 4) / 10),
						(byte)Math.Min(255, (g * 6 + 255 * 4) / 10),
						(byte)Math.Min(255, (b * 6 + 255 * 4) / 10));
				}
				_accent = c;
				return c;
			}
		}
		catch
		{
		}
		_accent = fallback;
		return fallback;
	}

	public static Brush Accent()
	{
		return new SolidColorBrush(AccentColor());
	}

	public static Brush AccentText()
	{
		return new SolidColorBrush(IsDark() ? C(0, 0, 0) : C(255, 255, 255));
	}

	public static Brush AccentSubtle()
	{
		Color c = AccentColor();
		// 次级强调：把这个强调色朝背景方向混一点，得到比主强调更淡的同色。
		// 不能用降低 alpha 的办法 —— 混到卡片上会透出下层，看起来发灰。
		byte toward = IsDark() ? (byte)40 : (byte)225;
		return new SolidColorBrush(Color.FromArgb(255,
			(byte)((c.R + toward * 2) / 3),
			(byte)((c.G + toward * 2) / 3),
			(byte)((c.B + toward * 2) / 3)));
	}

	/// <summary>系统强调色的纯色版（给药丸、徽标用，不用渐变）。</summary>
	public static Brush SolidAccent()
	{
		return new SolidColorBrush(AccentColor());
	}

	// —— 兼容旧调用点：不再返回渐变，改回纯色，避免看起来像网页 ——

	public static LinearGradientBrush Grad(Color from, Color to, double angle = 45.0)
	{
		double rad = angle * Math.PI / 180.0;
		double cx = Math.Cos(rad) * 0.5;
		double cy = Math.Sin(rad) * 0.5;
		LinearGradientBrush brush = new LinearGradientBrush
		{
			StartPoint = new Point(0.5 - cx, 0.5 + cy),
			EndPoint = new Point(0.5 + cx, 0.5 - cy)
		};
		brush.GradientStops.Add(new GradientStop
		{
			Color = from,
			Offset = 0.0
		});
		brush.GradientStops.Add(new GradientStop
		{
			Color = to,
			Offset = 1.0
		});
		return brush;
	}

	public static LinearGradientBrush AccentGradient()
	{
		Color color = AccentColor();
		return Grad(color, color, 135.0);
	}

	public static LinearGradientBrush PageGradient(bool dark)
	{
		Color color = dark ? C(32, 32, 32) : C(243, 243, 243);
		return Grad(color, color, 135.0);
	}

	public static TextBlock Txt(string text, double size = 14.0, bool bold = false, Brush? brush = null)
	{
		TextBlock textBlock = new TextBlock
		{
			Text = text,
			FontSize = Snap(size),
			FontFamily = Font(),
			FontWeight = bold ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
			TextWrapping = TextWrapping.Wrap,
			// 让文字基线和像素网格对齐：否则在 125% / 150% 下字形边缘会有半像素，
			// 看起来就是「发虚」。系统自带应用的每一个 TextBlock 都开着它。
			UseLayoutRounding = true,
			IsTextScaleFactorEnabled = true
		};
		textBlock.Foreground = brush ?? Text();
		return textBlock;
	}

	public static TextBlock Ellipsis(string text, double size = 13.0, Brush? brush = null)
	{
		TextBlock textBlock = Txt(text, size, bold: false, brush);
		textBlock.TextWrapping = TextWrapping.NoWrap;
		textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
		return textBlock;
	}

	public static FontIcon Icon(string glyph, double size = 16.0, Brush? brush = null)
	{
		// 图标字号不吸附到排版阶梯（图标没有「正文 14px」的概念），
		// 但必须落在整数上，否则字体渲染会用小数像素取样，边缘发灰。
		double glyphSize = Math.Round(size);
		if (glyphSize < 12.0)
		{
			glyphSize = 12.0;
		}
		FontIcon fontIcon = new FontIcon
		{
			Glyph = glyph,
			FontSize = glyphSize,
			UseLayoutRounding = true,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center
		};
		fontIcon.Foreground = brush ?? Text();
		return fontIcon;
	}

	/// <summary>小方形图标块。用 4px 圆角、系统强调色，跟「设置」里的应用图标一致。</summary>
	public static Border Badge(string glyph, double size, double iconSize)
	{
		return new Border
		{
			Width = size,
			Height = size,
			CornerRadius = new CornerRadius(RadiusSmall),
			Background = Accent(),
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Left,
			Child = Icon(glyph, iconSize, AccentText())
		};
	}

	public static Border Card(string title, string? subtitle, out StackPanel body)
	{
		return Card(title, subtitle, null, out body);
	}

	public static Border Card(string title, string? subtitle, string? glyph, out StackPanel body)
	{
		body = new StackPanel
		{
			Spacing = 8.0
		};
		StackPanel inner = new StackPanel
		{
			Spacing = 10.0
		};
		StackPanel head = new StackPanel
		{
			Spacing = 1.0
		};
		if (string.IsNullOrEmpty(glyph))
		{
			head.Children.Add(Txt(title, 14.0, bold: true, Text()));
		}
		else
		{
			StackPanel row = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 8.0,
				VerticalAlignment = VerticalAlignment.Center
			};
			row.Children.Add(Icon(glyph, 14.0, Accent()));
			row.Children.Add(Txt(title, 14.0, bold: true, Text()));
			head.Children.Add(row);
		}
		if (!string.IsNullOrEmpty(subtitle))
		{
			TextBlock textBlock = Txt(subtitle, 12.0, bold: false, Secondary());
			textBlock.Margin = new Thickness(string.IsNullOrEmpty(glyph) ? 0.0 : 22.0, 0.0, 0.0, 0.0);
			head.Children.Add(textBlock);
		}
		inner.Children.Add(head);
		inner.Children.Add(body);
		return new Border
		{
			Background = Card(),
			BorderBrush = CardStroke(),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(Radius),
			// Fluent 卡片四边都是 16，之前上边 14 会让标题贴得比系统卡片更近。
			Padding = new Thickness(16.0, 16.0, 16.0, 16.0),
			UseLayoutRounding = true,
			Child = inner
		};
	}

	public static Border Pill(string text, Brush background, Brush foreground, out TextBlock label)
	{
		label = Txt(text, 12.0, bold: false, foreground);
		label.TextWrapping = TextWrapping.NoWrap;
		return new Border
		{
			Background = background,
			CornerRadius = new CornerRadius(11.0),
			Padding = new Thickness(9.0, 2.0, 9.0, 3.0),
			Child = label
		};
	}

	/// <summary>
	/// 状态胶囊：系统里「已连接」这类状态一律是带一点底色的小圆角块，
	/// 不是实心强调色块。用它替换原来的 AccentGradient。
	/// </summary>
	public static Border StatusPill(string text, out TextBlock label)
	{
		bool dark = IsDark();
		label = Txt(text, 12.0, bold: false, dark ? (Brush)Text() : Accent());
		label.TextWrapping = TextWrapping.NoWrap;
		return new Border
		{
			Background = new SolidColorBrush(dark ? C(0, 95, 184, 52) : C(0, 95, 184, 26)),
			// 系统的 InfoBadge 是全圆角（半径=高/2），4px 圆角看起来像网页标签。
			CornerRadius = new CornerRadius(10.0),
			Padding = new Thickness(8.0, 2.0, 8.0, 3.0),
			UseLayoutRounding = true,
			Child = label
		};
	}

	public static Grid TwoColumn(double left, double right)
	{
		Grid grid = new Grid
		{
			ColumnSpacing = 14.0
		};
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(left, GridUnitType.Star)
		});
		grid.ColumnDefinitions.Add(new ColumnDefinition
		{
			Width = new GridLength(right, GridUnitType.Star)
		});
		return grid;
	}

	public static Expander Section(string title, string glyph, UIElement content, bool expanded = true)
	{
		return new Expander
		{
			Header = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				Spacing = 8.0,
				Children =
				{
					Icon(glyph, 15.0, Secondary()),
					Txt(title, 14.0, bold: true)
				}
			},
			Content = content,
			IsExpanded = expanded,
			HorizontalAlignment = HorizontalAlignment.Stretch,
			HorizontalContentAlignment = HorizontalAlignment.Stretch
		};
	}
}
