using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.Runtime.InteropServices;
using HuaweiShare.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using WinRT;
using WinRT.HuaweiShareVtableClasses;

namespace HuaweiShare.Views;

[WinRTRuntimeClassName("Microsoft.UI.Xaml.IUIElementOverrides")]
[WinRTExposedType(typeof(HuaweiShare_Views_ReceivePageWinRTTypeDetails))]
public sealed class SettingsPage : Page, IComponentConnector
{
	private bool _suppress;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock VersionText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock EngineStateText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button MenuButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock MenuStateText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBox DeviceNameBox;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ToggleSwitch AutostartToggle;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	public SettingsPage()
	{
		InitializeComponent();
		base.Loaded += delegate
		{
			Load();
		};
	}

	private void Load()
	{
		_suppress = true;
		AutostartToggle.IsOn = AutostartService.IsEnabled;
		DeviceNameBox.Text = Environment.MachineName;
		bool isInstalled = ContextMenuService.IsInstalled;
		MenuStateText.Text = (isInstalled ? "已安装。右键文件或文件夹即可看到「发送到华为设备」" : "未安装。安装后右键文件即可直接发送");
		MenuButton.Content = (isInstalled ? "重新安装" : "安装");
		VersionText.Text = "HuaweiShare 0.1.0 · 引擎 " + EngineVersion();
		try
		{
			TextBlock engineStateText = EngineStateText;
			string text = EngineApi.LastError();
			engineStateText.Text = ((text != null && text.Length > 0) ? ("引擎状态：" + text) : "引擎状态：就绪");
		}
		catch
		{
			EngineStateText.Text = "引擎状态：未加载（hsharengine.dll 缺失）";
		}
		_suppress = false;
	}

	private static string EngineVersion()
	{
		try
		{
			nint num = EngineApi.hse_version();
			return (num == IntPtr.Zero) ? "未知" : (Marshal.PtrToStringUTF8(num) ?? "未知");
		}
		catch
		{
			return "未加载";
		}
	}

	private void AutostartToggle_Toggled(object sender, RoutedEventArgs e)
	{
		if (!_suppress)
		{
			AutostartService.SetEnabled(AutostartToggle.IsOn);
		}
	}

	private void MenuButton_Click(object sender, RoutedEventArgs e)
	{
		try
		{
			ContextMenuService.Install();
			Load();
		}
		catch (Exception ex)
		{
			MenuStateText.Text = "安装失败：" + ex.Message;
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("ms-appx:///Views/SettingsPage.xaml");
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
			VersionText = target.As<TextBlock>();
			break;
		case 3:
			EngineStateText = target.As<TextBlock>();
			break;
		case 4:
			MenuButton = target.As<Button>();
			MenuButton.Click += MenuButton_Click;
			break;
		case 5:
			MenuStateText = target.As<TextBlock>();
			break;
		case 6:
			DeviceNameBox = target.As<TextBox>();
			break;
		case 7:
			AutostartToggle = target.As<ToggleSwitch>();
			AutostartToggle.Toggled += AutostartToggle_Toggled;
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
