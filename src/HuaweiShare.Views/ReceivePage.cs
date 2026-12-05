using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using HuaweiShare.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using WinRT;
using WinRT.HuaweiShareVtableClasses;
using WinRT.Interop;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace HuaweiShare.Views;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
[WinRTExposedType(typeof(HuaweiShare_Views_ReceivePageWinRTTypeDetails))]
public sealed class ReceivePage : Page, IComponentConnector
{
	private bool _suppressToggle;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock LocalAddressText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ToggleSwitch AutoAcceptToggle;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBox DestBox;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button ToggleServiceButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button OpenDestButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock ServiceStateText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock ServiceDetailText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	public ReceivePage()
	{
		InitializeComponent();
		base.Loaded += delegate
		{
			Refresh();
		};
	}

	private void Refresh()
	{
		try
		{
			DestBox.Text = EngineApi.ReadString(EngineApi.hse_current_dest()) ?? "";
			_suppressToggle = true;
			AutoAcceptToggle.IsOn = EngineApi.hse_auto_accept() != 0;
			_suppressToggle = false;
			LocalAddressText.Text = EngineApi.ReadString(EngineApi.hse_local_address()) ?? "—";
		}
		catch
		{
			ServiceDetailText.Text = "引擎未就绪";
		}
		UpdateServiceState();
	}

	private void UpdateServiceState()
	{
		bool isRunning = ReceiverService.IsRunning;
		ServiceStateText.Text = (isRunning ? "接收服务运行中" : "接收服务已停止");
		// 「所有人可见」那条提示不在这里——这个页面没有被实例化（主窗口的接收卡片是
		// SendPage.BuildReceiveCard 用代码搭的），写在这儿永远不会显示。真正的提示
		// 在 SendPage.BuildReceiveCard() 里。这里只保留服务状态本身。
		ServiceDetailText.Text = (isRunning ? ("监听 0.0.0.0:5684，保存到 " + DestBox.Text) : "点击「启动接收」开始监听，设备即可向你发送文件");
		ToggleServiceButton.Content = (isRunning ? "停止接收" : "启动接收");
	}

	private void ToggleServiceButton_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			if (ReceiverService.IsRunning)
			{
				ReceiverService.Stop();
			}
			else
			{
				ReceiverService.Start(DestBox.Text, null, 5684);
			}
		}
		catch (Exception ex)
		{
			ServiceDetailText.Text = ex.Message;
		}
		UpdateServiceState();
	}

	private async void ChangeDestButton_Click(object sender, RoutedEventArgs e)
	{
		FolderPicker folderPicker = new FolderPicker();
		nint windowHandle = WindowNative.GetWindowHandle(App.MainWindow);
		InitializeWithWindow.Initialize(folderPicker, windowHandle);
		folderPicker.SuggestedStartLocation = PickerLocationId.Downloads;
		StorageFolder storageFolder = await folderPicker.PickSingleFolderAsync();
		if (storageFolder == null)
		{
			return;
		}
		try
		{
			nint num = EngineApi.ToUtf8(storageFolder.Path);
			try
			{
				if (EngineApi.hse_set_dest(num) != 0)
				{
					ServiceDetailText.Text = EngineApi.LastError();
					return;
				}
			}
			finally
			{
				EngineApi.Free(num);
			}
			DestBox.Text = storageFolder.Path;
			UpdateServiceState();
		}
		catch (Exception ex)
		{
			ServiceDetailText.Text = ex.Message;
		}
	}

	private void AutoAcceptToggle_Toggled(object sender, RoutedEventArgs e)
	{
		if (_suppressToggle)
		{
			return;
		}
		try
		{
			EngineApi.hse_set_auto_accept(AutoAcceptToggle.IsOn ? 1 : 0);
		}
		catch
		{
		}
	}

	private void OpenDestButton_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			string text = DestBox.Text;
			if (!string.IsNullOrEmpty(text))
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = text,
					UseShellExecute = true
				});
			}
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
			Uri resourceLocator = new Uri("ms-appx:///Views/ReceivePage.xaml");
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
			LocalAddressText = target.As<TextBlock>();
			break;
		case 3:
			AutoAcceptToggle = target.As<ToggleSwitch>();
			AutoAcceptToggle.Toggled += AutoAcceptToggle_Toggled;
			break;
		case 4:
			DestBox = target.As<TextBox>();
			break;
		case 5:
			target.As<Button>().Click += ChangeDestButton_Click;
			break;
		case 6:
			ToggleServiceButton = target.As<Button>();
			ToggleServiceButton.Click += ToggleServiceButton_Click;
			break;
		case 7:
			OpenDestButton = target.As<Button>();
			OpenDestButton.Click += OpenDestButton_Click;
			break;
		case 8:
			ServiceStateText = target.As<TextBlock>();
			break;
		case 9:
			ServiceDetailText = target.As<TextBlock>();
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
