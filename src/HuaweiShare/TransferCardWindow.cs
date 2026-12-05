using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Threading.Tasks;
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
public sealed class TransferCardWindow : Window, IComponentConnector
{
	private readonly DispatcherTimer? _timer;

	private double _scale = 1.0;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock TitleText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock DetailText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock PercentText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ProgressRing Ring;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Border DoneBadge;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Border FailBadge;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	public TransferCardWindow(string target)
	{
		InitializeComponent();
		base.Title = "传输";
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
			_scale = Win32Window.ScaleFor(windowHandle);
			base.AppWindow.IsShownInSwitchers = false;
			Win32Window.ApplyRoundedCorners(windowHandle);
			Win32Window.ClearSystemBorder(windowHandle, Ui.IsDark());
			Win32Window.TrimTopLine(windowHandle);
			if (base.Content is FrameworkElement themeRoot)
			{
				themeRoot.RequestedTheme = (Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light);
			}
			Resize(380, 118);
			MoveToCorner();
		}
		catch
		{
		}
		TitleText.Text = target;
		DetailText.Text = "准备中…";
		PercentText.Text = "0%";
	}

	private void Resize(int logicalW, int logicalH)
	{
		try
		{
			double num = base.Content?.XamlRoot?.RasterizationScale ?? _scale;
			if (num <= 0.0)
			{
				num = 1.0;
			}
			_scale = num;
			base.AppWindow.Resize(new SizeInt32((int)Math.Round((double)logicalW * num), (int)Math.Round((double)logicalH * num)));
		}
		catch
		{
		}
	}

	private void MoveToCorner()
	{
		try
		{
			RectInt32 workArea = DisplayArea.GetFromWindowId(base.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
			SizeInt32 size = base.AppWindow.Size;
			int num = (int)(24.0 * _scale);
			int x = workArea.X + workArea.Width - size.Width - num;
			int y = workArea.Y + workArea.Height - size.Height - num;
			base.AppWindow.Move(new PointInt32(x, y));
		}
		catch
		{
		}
	}

	public void ShowCard()
	{
		try
		{
			base.AppWindow.Show();
			base.AppWindow.MoveInZOrderAtTop();
			Resize(380, 118);
			MoveToCorner();
		}
		catch
		{
		}
	}

	public void UpdateProgress(double percent, string detail)
	{
		try
		{
			Ring.IsActive = true;
			Ring.IsIndeterminate = true;
			Ring.Visibility = Visibility.Visible;
			DoneBadge.Visibility = Visibility.Collapsed;
			FailBadge.Visibility = Visibility.Collapsed;
			PercentText.Text = $"{percent:F0}%";
			if (!string.IsNullOrEmpty(detail))
			{
				DetailText.Text = detail;
			}
		}
		catch
		{
		}
	}

	public async void ShowDone(string totalSize, int stayMs = 3500)
	{
		try
		{
			Ring.IsActive = false;
			Ring.Visibility = Visibility.Collapsed;
			DoneBadge.Visibility = Visibility.Visible;
			FailBadge.Visibility = Visibility.Collapsed;
			PercentText.Text = "100%";
			DetailText.Text = "已完成 · " + totalSize;
			Resize(380, 118);
			await Task.Delay(stayMs);
			Close();
		}
		catch
		{
		}
	}

	public async void ShowFailed(string reason, int stayMs = 5000)
	{
		try
		{
			Ring.IsActive = false;
			Ring.Visibility = Visibility.Collapsed;
			DoneBadge.Visibility = Visibility.Collapsed;
			FailBadge.Visibility = Visibility.Visible;
			PercentText.Text = "";
			DetailText.Text = reason;
			Resize(380, 118);
			await Task.Delay(stayMs);
			Close();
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
			Uri resourceLocator = new Uri("ms-appx:///TransferCardWindow.xaml");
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
			TitleText = target.As<TextBlock>();
			break;
		case 3:
			DetailText = target.As<TextBlock>();
			break;
		case 4:
			PercentText = target.As<TextBlock>();
			break;
		case 5:
			Ring = target.As<ProgressRing>();
			break;
		case 6:
			DoneBadge = target.As<Border>();
			break;
		case 7:
			FailBadge = target.As<Border>();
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




