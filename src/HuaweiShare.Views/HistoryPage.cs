using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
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
public sealed class HistoryPage : Page, IComponentConnector
{
	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private interface IHistoryPage_Bindings
	{
		void Initialize();

		void Update();

		void StopTracking();

		void DisconnectUnloadedObject(int connectionId);
	}

	private interface IHistoryPage_BindingsScopeConnector
	{
		WeakReference Parent { get; set; }

		bool ContainsElement(int connectionId);

		void RegisterForElementConnection(int connectionId, IComponentConnector connector);
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	private static class XamlBindingSetters
	{
		public static void Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(TextBlock obj, string value, string targetNullValue)
		{
			if (value == null && targetNullValue != null)
			{
				value = targetNullValue;
			}
			obj.Text = value ?? string.Empty;
		}

		public static void Set_Microsoft_UI_Xaml_Controls_FontIcon_Glyph(FontIcon obj, string value, string targetNullValue)
		{
			if (value == null && targetNullValue != null)
			{
				value = targetNullValue;
			}
			obj.Glyph = value ?? string.Empty;
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	[WinRTRuntimeClassName("Microsoft.UI.Xaml.IDataTemplateExtension")]
	[WinRTExposedType(typeof(HuaweiShare_SendPopupWindow_SendPopupWindow_obj15_BindingsWinRTTypeDetails))]
	private class HistoryPage_obj5_Bindings : IDataTemplateExtension, IDataTemplateComponent, IComponentConnector, IHistoryPage_Bindings
	{
		private TransferRecord dataRoot;

		private bool initialized;

		private const int NOT_PHASED = int.MinValue;

		private const int DATA_CHANGED = 1073741824;

		private bool removedDataContextHandler;

		private WeakReference obj5;

		private TextBlock obj6;

		private TextBlock obj7;

		private TextBlock obj8;

		private TextBlock obj9;

		private TextBlock obj10;

		private FontIcon obj11;

		public void Connect(int connectionId, object target)
		{
			switch (connectionId)
			{
			case 5:
				obj5 = new WeakReference(target.As<Grid>());
				break;
			case 6:
				obj6 = target.As<TextBlock>();
				break;
			case 7:
				obj7 = target.As<TextBlock>();
				break;
			case 8:
				obj8 = target.As<TextBlock>();
				break;
			case 9:
				obj9 = target.As<TextBlock>();
				break;
			case 10:
				obj10 = target.As<TextBlock>();
				break;
			case 11:
				obj11 = target.As<FontIcon>();
				break;
			}
		}

		[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
		[DebuggerNonUserCode]
		public IComponentConnector GetBindingConnector(int connectionId, object target)
		{
			return null;
		}

		public void DataContextChangedHandler(FrameworkElement sender, DataContextChangedEventArgs args)
		{
			if (SetDataRoot(args.NewValue))
			{
				Update();
			}
		}

		public bool ProcessBinding(uint phase)
		{
			throw new NotImplementedException();
		}

		public int ProcessBindings(ContainerContentChangingEventArgs args)
		{
			int nextPhase = -1;
			ProcessBindings(args.Item, args.ItemIndex, (int)args.Phase, out nextPhase);
			return nextPhase;
		}

		public void ResetTemplate()
		{
			Recycle();
		}

		public void ProcessBindings(object item, int itemIndex, int phase, out int nextPhase)
		{
			nextPhase = -1;
			if (phase == 0)
			{
				nextPhase = -1;
				SetDataRoot(item);
				if (!removedDataContextHandler)
				{
					removedDataContextHandler = true;
					Grid grid = obj5.Target as Grid;
					if (grid != null)
					{
						grid.DataContextChanged -= DataContextChangedHandler;
					}
				}
				initialized = true;
			}
			Update_(item.As<TransferRecord>(), 1 << phase);
		}

		public void Recycle()
		{
		}

		public void Initialize()
		{
			if (!initialized)
			{
				Update();
			}
		}

		public void Update()
		{
			Update_(dataRoot, int.MinValue);
			initialized = true;
		}

		public void StopTracking()
		{
		}

		public void DisconnectUnloadedObject(int connectionId)
		{
			throw new ArgumentException("No unloadable elements to disconnect.");
		}

		public bool SetDataRoot(object newDataRoot)
		{
			if (newDataRoot != null)
			{
				dataRoot = newDataRoot.As<TransferRecord>();
				return true;
			}
			return false;
		}

		private void Update_(TransferRecord obj, int phase)
		{
			if (obj != null && (phase & -2147483647) != 0)
			{
				Update_Time(obj.Time, phase);
				Update_Size(obj.Size, phase);
				Update_Result(obj.Result, phase);
				Update_Peer(obj.Peer, phase);
				Update_Files(obj.Files, phase);
				Update_DirectionGlyph(obj.DirectionGlyph, phase);
			}
		}

		private void Update_Time(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(obj6, obj, null);
			}
		}

		private void Update_Size(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(obj7, obj, null);
			}
		}

		private void Update_Result(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(obj8, obj, null);
			}
		}

		private void Update_Peer(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(obj9, obj, null);
			}
		}

		private void Update_Files(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_TextBlock_Text(obj10, obj, null);
			}
		}

		private void Update_DirectionGlyph(string obj, int phase)
		{
			if ((phase & -2147483647) != 0)
			{
				XamlBindingSetters.Set_Microsoft_UI_Xaml_Controls_FontIcon_Glyph(obj11, obj, null);
			}
		}
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private ListView RecordList;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private StackPanel EmptyPanel;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock AvgSpeedText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock TotalSizeText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock SuccessCountText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock TotalCountText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private Button RefreshButton;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private TextBlock SummaryText;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private bool _contentLoaded;

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	private IHistoryPage_Bindings Bindings;

	public HistoryPage()
	{
		InitializeComponent();
		base.Loaded += delegate
		{
			Load();
		};
	}

	private void RefreshButton_Click(object sender, RoutedEventArgs e)
	{
		Load();
	}

	private void Load()
	{
		List<TransferRecord> list;
		try
		{
			list = HistoryService.Read(300);
		}
		catch (Exception ex)
		{
			SummaryText.Text = "读取失败：" + ex.Message;
			return;
		}
		RecordList.ItemsSource = list;
		EmptyPanel.Visibility = ((list.Count != 0) ? Visibility.Collapsed : Visibility.Visible);
		var (num, num2, bytes, num3) = HistoryService.Summarize(list);
		TotalCountText.Text = num.ToString();
		SuccessCountText.Text = num2.ToString();
		TotalSizeText.Text = SendProgress.HumanSize(bytes);
		AvgSpeedText.Text = ((num3 > 0.0) ? $"{num3:F1} MB/s" : "—");
		int value = ((num != 0) ? (num2 * 100 / num) : 0);
		SummaryText.Text = ((num == 0) ? "暂无记录" : $"共 {num} 次，成功率 {value}%");
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri resourceLocator = new Uri("ms-appx:///Views/HistoryPage.xaml");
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
			RecordList = target.As<ListView>();
			break;
		case 3:
			EmptyPanel = target.As<StackPanel>();
			break;
		case 12:
			AvgSpeedText = target.As<TextBlock>();
			break;
		case 13:
			TotalSizeText = target.As<TextBlock>();
			break;
		case 14:
			SuccessCountText = target.As<TextBlock>();
			break;
		case 15:
			TotalCountText = target.As<TextBlock>();
			break;
		case 16:
			RefreshButton = target.As<Button>();
			RefreshButton.Click += RefreshButton_Click;
			break;
		case 17:
			SummaryText = target.As<TextBlock>();
			break;
		}
		_contentLoaded = true;
	}

	[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
	[DebuggerNonUserCode]
	public IComponentConnector GetBindingConnector(int connectionId, object target)
	{
		IComponentConnector result = null;
		if (connectionId == 5)
		{
			Grid grid = (Grid)target;
			HistoryPage_obj5_Bindings historyPage_obj5_Bindings = new HistoryPage_obj5_Bindings();
			result = historyPage_obj5_Bindings;
			historyPage_obj5_Bindings.SetDataRoot(grid.DataContext);
			grid.DataContextChanged += historyPage_obj5_Bindings.DataContextChangedHandler;
			DataTemplate.SetExtensionInstance(grid, historyPage_obj5_Bindings);
			XamlBindingHelper.SetDataTemplateComponent(grid, historyPage_obj5_Bindings);
		}
		return result;
	}
}
