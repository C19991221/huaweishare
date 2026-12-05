using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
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
public sealed class ConfirmWindow : Window, IComponentConnector
{
	private const int DefaultTimeoutSeconds = 30;

	private readonly DispatcherTimer _timer;

	private readonly TaskCompletionSource<bool> _result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

	private readonly int _timeoutSeconds;

	private int _remaining;

	private bool _settled;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button RejectButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button AcceptButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock PeerText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock DetailText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ProgressBar Countdown;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock CountdownText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	public Task<bool> Result => _result.Task;

	public ConfirmWindow(string peer, int files, int folders, ulong bytes, int timeoutSeconds = 30)
	{
		InitializeComponent();
		_timeoutSeconds = ((timeoutSeconds > 0) ? timeoutSeconds : 30);
		_remaining = _timeoutSeconds;
		base.Title = "接收确认";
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
			nint windowHandle = WindowNative.GetWindowHandle(this);
			double num = Win32Window.ScaleFor(windowHandle);
			base.AppWindow.IsShownInSwitchers = false;
			base.AppWindow.Resize(new SizeInt32((int)Math.Round(400.0 * num), (int)Math.Round(228.0 * num)));
			Win32Window.ApplyRoundedCorners(windowHandle);
			Win32Window.ClearSystemBorder(windowHandle, Ui.IsDark());
			Win32Window.TrimTopLine(windowHandle);
			if (base.Content is FrameworkElement themeRoot)
			{
				themeRoot.RequestedTheme = (Ui.IsDark() ? ElementTheme.Dark : ElementTheme.Light);
			}
			CenterOnScreen();
		}
		catch
		{
		}
		PeerText.Text = "来自 " + peer;
		string text = ((folders > 0) ? $"{folders} 个文件夹 · {files} 个文件，共 {SendProgress.HumanSize(bytes)}" : $"{files} 个文件，共 {SendProgress.HumanSize(bytes)}");
		DetailText.Text = text + "\n是否接收？";
		Countdown.Minimum = 0.0;
		Countdown.Maximum = 100.0;
		Countdown.Value = 100.0;
		CountdownText.Text = $"{_remaining} 秒后自动拒绝";
		_timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(1.0)
		};
		_timer.Tick += delegate
		{
			OnTick();
		};
		_timer.Start();
		base.Closed += delegate
		{
			_timer.Stop();
			Settle(accepted: false);
		};
	}

	public void ShowCard()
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

	private void OnTick()
	{
		_remaining--;
		double val = (double)Math.Max(0, _remaining) * 100.0 / (double)_timeoutSeconds;
		Countdown.Value = Math.Max(0.0, val);
		CountdownText.Text = $"{Math.Max(0, _remaining)} 秒后自动拒绝";
		if (_remaining <= 0)
		{
			_timer.Stop();
			Settle(accepted: false);
		}
	}

	private void AcceptButton_Click(object sender, RoutedEventArgs e)
	{
		_timer.Stop();
		Settle(accepted: true);
	}

	private void RejectButton_Click(object sender, RoutedEventArgs e)
	{
		_timer.Stop();
		Settle(accepted: false);
	}

	private void Settle(bool accepted)
	{
		if (_settled)
		{
			return;
		}
		_settled = true;
		_result.TrySetResult(accepted);
		try
		{
			Close();
		}
		catch
		{
		}
	}

	public void ForceClose()
	{
		_timer.Stop();
		Settle(accepted: false);
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("ms-appx:///ConfirmWindow.xaml");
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
			RejectButton = target.As<Button>();
			RejectButton.Click += RejectButton_Click;
			break;
		case 3:
			AcceptButton = target.As<Button>();
			AcceptButton.Click += AcceptButton_Click;
			break;
		case 4:
			PeerText = target.As<TextBlock>();
			break;
		case 5:
			DetailText = target.As<TextBlock>();
			break;
		case 6:
			Countdown = target.As<ProgressBar>();
			break;
		case 7:
			CountdownText = target.As<TextBlock>();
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




