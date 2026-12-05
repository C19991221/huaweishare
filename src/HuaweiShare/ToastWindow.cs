using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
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
public sealed class ToastWindow : Window, IComponentConnector
{
	private const int LifeSeconds = 6;

	private static readonly List<ToastWindow> Live = new List<ToastWindow>();

	private readonly DispatcherTimer _timer;

	private int _remaining = 6;

	private bool _paused;

	private bool _closing;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ProgressBar LifeBar;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Border IconBadge;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock TitleText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock BodyText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private FontIcon IconGlyph;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	public ToastWindow(string title, string body, bool isError = false)
	{
		InitializeComponent();
		base.Title = "通知";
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
			nint windowHandle = WindowNative.GetWindowHandle(this);
			double num = Win32Window.ScaleFor(windowHandle);
			base.AppWindow.IsShownInSwitchers = false;
			base.AppWindow.Resize(new SizeInt32((int)Math.Round(364.0 * num), (int)Math.Round(92.0 * num)));
			Win32Window.ApplyRoundedCorners(windowHandle);
			Win32Window.ClearSystemBorder(windowHandle, Ui.IsDark());
			Win32Window.TrimTopLine(windowHandle);
			if (base.Content is FrameworkElement themeRoot)
			{
				themeRoot.RequestedTheme = (Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light);
			}
		}
		catch
		{
		}
		TitleText.Text = title;
		BodyText.Text = body;
		if (isError)
		{
			IconBadge.Background = (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"];
			IconGlyph.Glyph = "\ue711";
		}
		if (base.Content is FrameworkElement frameworkElement)
		{
			frameworkElement.PointerEntered += delegate
			{
				_paused = true;
			};
			frameworkElement.PointerExited += delegate
			{
				_paused = false;
			};
			frameworkElement.PointerPressed += delegate
			{
				CloseToast();
			};
		}
		_timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(1.0)
		};
		_timer.Tick += delegate
		{
			if (!_paused)
			{
				_remaining--;
				LifeBar.Value = Math.Max(0.0, (double)_remaining * 100.0 / 6.0);
				if (_remaining <= 0)
				{
					CloseToast();
				}
			}
		};
		base.Closed += delegate
		{
			Live.Remove(this);
		};
		Live.Add(this);
	}

	public void ShowToast()
	{
		try
		{
			base.AppWindow.Show();
			base.AppWindow.MoveInZOrderAtTop();
			Reposition();
			_timer.Start();
		}
		catch
		{
		}
	}

	private static void Reposition()
	{
		try
		{
			if (Live.Count != 0)
			{
				ToastWindow toastWindow = Live[0];
				RectInt32 workArea = DisplayArea.GetFromWindowId(toastWindow.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
				SizeInt32 size = toastWindow.AppWindow.Size;
				int num = (int)((double)size.Height * 0.12);
				int num2 = (int)((double)size.Height * 0.3);
				int num3 = workArea.Y + workArea.Height - num2 - size.Height;
				for (int num4 = Live.Count - 1; num4 >= 0; num4--)
				{
					ToastWindow toastWindow2 = Live[num4];
					SizeInt32 size2 = toastWindow2.AppWindow.Size;
					int x = workArea.X + workArea.Width - size2.Width - num2;
					toastWindow2.AppWindow.Move(new PointInt32(x, num3));
					num3 -= size2.Height + num;
				}
			}
		}
		catch
		{
		}
	}

	private void CloseToast()
	{
		if (!_closing)
		{
			_closing = true;
			_timer.Stop();
			try
			{
				Close();
			}
			catch
			{
			}
			Reposition();
		}
	}

	public static void Push(string title, string body, bool isError = false)
	{
		new ToastWindow(title, body, isError).ShowToast();
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("ms-appx:///ToastWindow.xaml");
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
			LifeBar = target.As<ProgressBar>();
			break;
		case 3:
			IconBadge = target.As<Border>();
			break;
		case 4:
			TitleText = target.As<TextBlock>();
			break;
		case 5:
			BodyText = target.As<TextBlock>();
			break;
		case 6:
			IconGlyph = target.As<FontIcon>();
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




