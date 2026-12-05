using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HuaweiShare.Views;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.XamlTypeInfo;
using Windows.UI;

namespace HuaweiShare.HuaweiShare_XamlTypeInfo;

[GeneratedCode("Microsoft.UI.Xaml.Markup.Compiler", " 3.0.0.2608")]
[DebuggerNonUserCode]
internal class XamlTypeInfoProvider
{
	private Dictionary<string, IXamlType> _xamlTypeCacheByName = new Dictionary<string, IXamlType>();

	private Dictionary<Type, IXamlType> _xamlTypeCacheByType = new Dictionary<Type, IXamlType>();

	private Dictionary<string, IXamlMember> _xamlMembers = new Dictionary<string, IXamlMember>();

	private string[] _typeNameTable;

	private Type[] _typeTable;

	private List<IXamlMetadataProvider> _otherProviders;

	private List<IXamlMetadataProvider> OtherProviders
	{
		get
		{
			if (_otherProviders == null)
			{
				List<IXamlMetadataProvider> list = new List<IXamlMetadataProvider>();
				IXamlMetadataProvider item = new XamlControlsXamlMetaDataProvider();
				list.Add(item);
				_otherProviders = list;
			}
			return _otherProviders;
		}
	}

	public IXamlType GetXamlTypeByType(Type type)
	{
		IXamlType value;
		lock (_xamlTypeCacheByType)
		{
			if (_xamlTypeCacheByType.TryGetValue(type, out value))
			{
				return value;
			}
			int num = LookupTypeIndexByType(type);
			if (num != -1)
			{
				value = CreateXamlType(num);
			}
			XamlUserType xamlUserType = value as XamlUserType;
			if (value == null || (xamlUserType != null && xamlUserType.IsReturnTypeStub && !xamlUserType.IsLocalType))
			{
				IXamlType xamlType = CheckOtherMetadataProvidersForType(type);
				if (xamlType != null && (xamlType.IsConstructible || value == null))
				{
					value = xamlType;
				}
			}
			if (value != null)
			{
				_xamlTypeCacheByName.Add(value.FullName, value);
				_xamlTypeCacheByType.Add(value.UnderlyingType, value);
			}
		}
		return value;
	}

	public IXamlType GetXamlTypeByName(string typeName)
	{
		if (string.IsNullOrEmpty(typeName))
		{
			return null;
		}
		IXamlType value;
		lock (_xamlTypeCacheByType)
		{
			if (_xamlTypeCacheByName.TryGetValue(typeName, out value))
			{
				return value;
			}
			int num = LookupTypeIndexByName(typeName);
			if (num != -1)
			{
				value = CreateXamlType(num);
			}
			XamlUserType xamlUserType = value as XamlUserType;
			if (value == null || (xamlUserType != null && xamlUserType.IsReturnTypeStub && !xamlUserType.IsLocalType))
			{
				IXamlType xamlType = CheckOtherMetadataProvidersForName(typeName);
				if (xamlType != null && (xamlType.IsConstructible || value == null))
				{
					value = xamlType;
				}
			}
			if (value != null)
			{
				_xamlTypeCacheByName.Add(value.FullName, value);
				_xamlTypeCacheByType.Add(value.UnderlyingType, value);
			}
		}
		return value;
	}

	public IXamlMember GetMemberByLongName(string longMemberName)
	{
		if (string.IsNullOrEmpty(longMemberName))
		{
			return null;
		}
		IXamlMember value;
		lock (_xamlMembers)
		{
			if (_xamlMembers.TryGetValue(longMemberName, out value))
			{
				return value;
			}
			value = CreateXamlMember(longMemberName);
			if (value != null)
			{
				_xamlMembers.Add(longMemberName, value);
			}
		}
		return value;
	}

	private void InitTypeTables()
	{
		_typeNameTable = new string[60];
		_typeNameTable[0] = "Microsoft.UI.Xaml.Controls.XamlControlsResources";
		_typeNameTable[1] = "Microsoft.UI.Xaml.ResourceDictionary";
		_typeNameTable[2] = "Object";
		_typeNameTable[3] = "Boolean";
		_typeNameTable[4] = "Windows.UI.Color";
		_typeNameTable[5] = "System.ValueType";
		_typeNameTable[6] = "Byte";
		_typeNameTable[7] = "Microsoft.UI.Xaml.Controls.ProgressBar";
		_typeNameTable[8] = "Microsoft.UI.Xaml.Controls.Primitives.RangeBase";
		_typeNameTable[9] = "Microsoft.UI.Xaml.Controls.ProgressBarTemplateSettings";
		_typeNameTable[10] = "Microsoft.UI.Xaml.DependencyObject";
		_typeNameTable[11] = "HuaweiShare.ConfirmWindow";
		_typeNameTable[12] = "Microsoft.UI.Xaml.Window";
		_typeNameTable[13] = "System.Threading.Tasks.Task`1<Boolean>";
		_typeNameTable[14] = "System.Threading.Tasks.Task";
		_typeNameTable[15] = "Microsoft.UI.Xaml.Controls.NavigationView";
		_typeNameTable[16] = "Microsoft.UI.Xaml.Controls.ContentControl";
		_typeNameTable[17] = "Microsoft.UI.Xaml.Controls.NavigationViewBackButtonVisible";
		_typeNameTable[18] = "System.Enum";
		_typeNameTable[19] = "Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode";
		_typeNameTable[20] = "Double";
		_typeNameTable[21] = "System.Collections.Generic.IList`1<Object>";
		_typeNameTable[22] = "Microsoft.UI.Xaml.Controls.AutoSuggestBox";
		_typeNameTable[23] = "Microsoft.UI.Xaml.UIElement";
		_typeNameTable[24] = "Microsoft.UI.Xaml.Controls.NavigationViewDisplayMode";
		_typeNameTable[25] = "Microsoft.UI.Xaml.DataTemplate";
		_typeNameTable[26] = "Microsoft.UI.Xaml.Style";
		_typeNameTable[27] = "Microsoft.UI.Xaml.Controls.StyleSelector";
		_typeNameTable[28] = "Microsoft.UI.Xaml.Controls.DataTemplateSelector";
		_typeNameTable[29] = "Microsoft.UI.Xaml.Controls.NavigationViewOverflowLabelMode";
		_typeNameTable[30] = "String";
		_typeNameTable[31] = "Microsoft.UI.Xaml.Controls.NavigationViewSelectionFollowsFocus";
		_typeNameTable[32] = "Microsoft.UI.Xaml.Controls.NavigationViewShoulderNavigationEnabled";
		_typeNameTable[33] = "Microsoft.UI.Xaml.Controls.NavigationViewTemplateSettings";
		_typeNameTable[34] = "Microsoft.UI.Xaml.Controls.NavigationViewItem";
		_typeNameTable[35] = "Microsoft.UI.Xaml.Controls.NavigationViewItemBase";
		_typeNameTable[36] = "Microsoft.UI.Xaml.Controls.IconElement";
		_typeNameTable[37] = "Microsoft.UI.Xaml.Controls.InfoBadge";
		_typeNameTable[38] = "Microsoft.UI.Xaml.Controls.Control";
		_typeNameTable[39] = "HuaweiShare.MainWindow";
		_typeNameTable[40] = "Microsoft.UI.Xaml.Controls.ItemsRepeater";
		_typeNameTable[41] = "Microsoft.UI.Xaml.FrameworkElement";
		_typeNameTable[42] = "Microsoft.UI.Xaml.Media.Brush";
		_typeNameTable[43] = "Microsoft.UI.Xaml.Controls.ItemCollectionTransitionProvider";
		_typeNameTable[44] = "Microsoft.UI.Xaml.Controls.ItemsSourceView";
		_typeNameTable[45] = "Microsoft.UI.Xaml.Controls.Layout";
		_typeNameTable[46] = "Microsoft.UI.Xaml.Controls.ProgressRing";
		_typeNameTable[47] = "Microsoft.UI.Xaml.Controls.ProgressRingTemplateSettings";
		_typeNameTable[48] = "HuaweiShare.SendPopupWindow";
		_typeNameTable[49] = "HuaweiShare.ToastWindow";
		_typeNameTable[50] = "HuaweiShare.TransferCardWindow";
		_typeNameTable[51] = "HuaweiShare.Views.HistoryPage";
		_typeNameTable[52] = "Microsoft.UI.Xaml.Controls.Page";
		_typeNameTable[53] = "Microsoft.UI.Xaml.Controls.UserControl";
		_typeNameTable[54] = "HuaweiShare.Views.ReceivePage";
		_typeNameTable[55] = "HuaweiShare.Views.SendPage";
		_typeNameTable[56] = "HuaweiShare.Views.SettingsPage";
		_typeNameTable[57] = "Microsoft.UI.Xaml.Controls.TreeViewNode";
		_typeNameTable[58] = "System.Collections.Generic.IList`1<Microsoft.UI.Xaml.Controls.TreeViewNode>";
		_typeNameTable[59] = "Int32";
		_typeTable = new Type[60];
		_typeTable[0] = typeof(XamlControlsResources);
		_typeTable[1] = typeof(ResourceDictionary);
		_typeTable[2] = typeof(object);
		_typeTable[3] = typeof(bool);
		_typeTable[4] = typeof(Color);
		_typeTable[5] = typeof(ValueType);
		_typeTable[6] = typeof(byte);
		_typeTable[7] = typeof(ProgressBar);
		_typeTable[8] = typeof(RangeBase);
		_typeTable[9] = typeof(ProgressBarTemplateSettings);
		_typeTable[10] = typeof(DependencyObject);
		_typeTable[11] = typeof(ConfirmWindow);
		_typeTable[12] = typeof(Window);
		_typeTable[13] = typeof(Task<bool>);
		_typeTable[14] = typeof(Task);
		_typeTable[15] = typeof(NavigationView);
		_typeTable[16] = typeof(ContentControl);
		_typeTable[17] = typeof(NavigationViewBackButtonVisible);
		_typeTable[18] = typeof(Enum);
		_typeTable[19] = typeof(NavigationViewPaneDisplayMode);
		_typeTable[20] = typeof(double);
		_typeTable[21] = typeof(IList<object>);
		_typeTable[22] = typeof(AutoSuggestBox);
		_typeTable[23] = typeof(UIElement);
		_typeTable[24] = typeof(NavigationViewDisplayMode);
		_typeTable[25] = typeof(DataTemplate);
		_typeTable[26] = typeof(Style);
		_typeTable[27] = typeof(StyleSelector);
		_typeTable[28] = typeof(DataTemplateSelector);
		_typeTable[29] = typeof(NavigationViewOverflowLabelMode);
		_typeTable[30] = typeof(string);
		_typeTable[31] = typeof(NavigationViewSelectionFollowsFocus);
		_typeTable[32] = typeof(NavigationViewShoulderNavigationEnabled);
		_typeTable[33] = typeof(NavigationViewTemplateSettings);
		_typeTable[34] = typeof(NavigationViewItem);
		_typeTable[35] = typeof(NavigationViewItemBase);
		_typeTable[36] = typeof(IconElement);
		_typeTable[37] = typeof(InfoBadge);
		_typeTable[38] = typeof(Control);
		_typeTable[39] = typeof(MainWindow);
		_typeTable[40] = typeof(ItemsRepeater);
		_typeTable[41] = typeof(FrameworkElement);
		_typeTable[42] = typeof(Brush);
		_typeTable[43] = typeof(ItemCollectionTransitionProvider);
		_typeTable[44] = typeof(ItemsSourceView);
		_typeTable[45] = typeof(Layout);
		_typeTable[46] = typeof(ProgressRing);
		_typeTable[47] = typeof(ProgressRingTemplateSettings);
		_typeTable[48] = typeof(SendPopupWindow);
		_typeTable[49] = typeof(ToastWindow);
		_typeTable[50] = typeof(TransferCardWindow);
		_typeTable[51] = typeof(HistoryPage);
		_typeTable[52] = typeof(Page);
		_typeTable[53] = typeof(UserControl);
		_typeTable[54] = typeof(ReceivePage);
		_typeTable[55] = typeof(SendPage);
		_typeTable[56] = typeof(SettingsPage);
		_typeTable[57] = typeof(TreeViewNode);
		_typeTable[58] = typeof(IList<TreeViewNode>);
		_typeTable[59] = typeof(int);
	}

	private int LookupTypeIndexByName(string typeName)
	{
		if (_typeNameTable == null)
		{
			InitTypeTables();
		}
		for (int i = 0; i < _typeNameTable.Length; i++)
		{
			if (string.CompareOrdinal(_typeNameTable[i], typeName) == 0)
			{
				return i;
			}
		}
		return -1;
	}

	private int LookupTypeIndexByType(Type type)
	{
		if (_typeTable == null)
		{
			InitTypeTables();
		}
		for (int i = 0; i < _typeTable.Length; i++)
		{
			if (type == _typeTable[i])
			{
				return i;
			}
		}
		return -1;
	}

	private object Activate_0_XamlControlsResources()
	{
		return new XamlControlsResources();
	}

	private object Activate_7_ProgressBar()
	{
		return new ProgressBar();
	}

	private object Activate_15_NavigationView()
	{
		return new NavigationView();
	}

	private object Activate_33_NavigationViewTemplateSettings()
	{
		return new NavigationViewTemplateSettings();
	}

	private object Activate_34_NavigationViewItem()
	{
		return new NavigationViewItem();
	}

	private object Activate_37_InfoBadge()
	{
		return new InfoBadge();
	}

	private object Activate_39_MainWindow()
	{
		return new MainWindow();
	}

	private object Activate_40_ItemsRepeater()
	{
		return new ItemsRepeater();
	}

	private object Activate_43_ItemCollectionTransitionProvider()
	{
		return new ItemCollectionTransitionProvider();
	}

	private object Activate_46_ProgressRing()
	{
		return new ProgressRing();
	}

	private object Activate_48_SendPopupWindow()
	{
		return new SendPopupWindow();
	}

	private object Activate_51_HistoryPage()
	{
		return new HistoryPage();
	}

	private object Activate_54_ReceivePage()
	{
		return new ReceivePage();
	}

	private object Activate_55_SendPage()
	{
		return new SendPage();
	}

	private object Activate_56_SettingsPage()
	{
		return new SettingsPage();
	}

	private object Activate_57_TreeViewNode()
	{
		return new TreeViewNode();
	}

	private void StaticInitializer_0_XamlControlsResources()
	{
		RuntimeHelpers.RunClassConstructor(typeof(XamlControlsResources).TypeHandle);
	}

	private void StaticInitializer_4_Color()
	{
		RuntimeHelpers.RunClassConstructor(typeof(Color).TypeHandle);
	}

	private void StaticInitializer_5_ValueType()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ValueType).TypeHandle);
	}

	private void StaticInitializer_6_Byte()
	{
		RuntimeHelpers.RunClassConstructor(typeof(byte).TypeHandle);
	}

	private void StaticInitializer_7_ProgressBar()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ProgressBar).TypeHandle);
	}

	private void StaticInitializer_9_ProgressBarTemplateSettings()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ProgressBarTemplateSettings).TypeHandle);
	}

	private void StaticInitializer_11_ConfirmWindow()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ConfirmWindow).TypeHandle);
	}

	private void StaticInitializer_13_Task()
	{
		RuntimeHelpers.RunClassConstructor(typeof(Task<bool>).TypeHandle);
	}

	private void StaticInitializer_14_Task()
	{
		RuntimeHelpers.RunClassConstructor(typeof(Task).TypeHandle);
	}

	private void StaticInitializer_15_NavigationView()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationView).TypeHandle);
	}

	private void StaticInitializer_17_NavigationViewBackButtonVisible()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewBackButtonVisible).TypeHandle);
	}

	private void StaticInitializer_18_Enum()
	{
		RuntimeHelpers.RunClassConstructor(typeof(Enum).TypeHandle);
	}

	private void StaticInitializer_19_NavigationViewPaneDisplayMode()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewPaneDisplayMode).TypeHandle);
	}

	private void StaticInitializer_21_IList()
	{
		RuntimeHelpers.RunClassConstructor(typeof(IList<object>).TypeHandle);
	}

	private void StaticInitializer_24_NavigationViewDisplayMode()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewDisplayMode).TypeHandle);
	}

	private void StaticInitializer_29_NavigationViewOverflowLabelMode()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewOverflowLabelMode).TypeHandle);
	}

	private void StaticInitializer_31_NavigationViewSelectionFollowsFocus()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewSelectionFollowsFocus).TypeHandle);
	}

	private void StaticInitializer_32_NavigationViewShoulderNavigationEnabled()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewShoulderNavigationEnabled).TypeHandle);
	}

	private void StaticInitializer_33_NavigationViewTemplateSettings()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewTemplateSettings).TypeHandle);
	}

	private void StaticInitializer_34_NavigationViewItem()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewItem).TypeHandle);
	}

	private void StaticInitializer_35_NavigationViewItemBase()
	{
		RuntimeHelpers.RunClassConstructor(typeof(NavigationViewItemBase).TypeHandle);
	}

	private void StaticInitializer_37_InfoBadge()
	{
		RuntimeHelpers.RunClassConstructor(typeof(InfoBadge).TypeHandle);
	}

	private void StaticInitializer_39_MainWindow()
	{
		RuntimeHelpers.RunClassConstructor(typeof(MainWindow).TypeHandle);
	}

	private void StaticInitializer_40_ItemsRepeater()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ItemsRepeater).TypeHandle);
	}

	private void StaticInitializer_43_ItemCollectionTransitionProvider()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ItemCollectionTransitionProvider).TypeHandle);
	}

	private void StaticInitializer_44_ItemsSourceView()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ItemsSourceView).TypeHandle);
	}

	private void StaticInitializer_45_Layout()
	{
		RuntimeHelpers.RunClassConstructor(typeof(Layout).TypeHandle);
	}

	private void StaticInitializer_46_ProgressRing()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ProgressRing).TypeHandle);
	}

	private void StaticInitializer_47_ProgressRingTemplateSettings()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ProgressRingTemplateSettings).TypeHandle);
	}

	private void StaticInitializer_48_SendPopupWindow()
	{
		RuntimeHelpers.RunClassConstructor(typeof(SendPopupWindow).TypeHandle);
	}

	private void StaticInitializer_49_ToastWindow()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ToastWindow).TypeHandle);
	}

	private void StaticInitializer_50_TransferCardWindow()
	{
		RuntimeHelpers.RunClassConstructor(typeof(TransferCardWindow).TypeHandle);
	}

	private void StaticInitializer_51_HistoryPage()
	{
		RuntimeHelpers.RunClassConstructor(typeof(HistoryPage).TypeHandle);
	}

	private void StaticInitializer_54_ReceivePage()
	{
		RuntimeHelpers.RunClassConstructor(typeof(ReceivePage).TypeHandle);
	}

	private void StaticInitializer_55_SendPage()
	{
		RuntimeHelpers.RunClassConstructor(typeof(SendPage).TypeHandle);
	}

	private void StaticInitializer_56_SettingsPage()
	{
		RuntimeHelpers.RunClassConstructor(typeof(SettingsPage).TypeHandle);
	}

	private void StaticInitializer_57_TreeViewNode()
	{
		RuntimeHelpers.RunClassConstructor(typeof(TreeViewNode).TypeHandle);
	}

	private void StaticInitializer_58_IList()
	{
		RuntimeHelpers.RunClassConstructor(typeof(IList<TreeViewNode>).TypeHandle);
	}

	private void MapAdd_0_XamlControlsResources(object instance, object key, object item)
	{
		((IDictionary<object, object>)instance).Add(key, item);
	}

	private void VectorAdd_21_IList(object instance, object item)
	{
		((ICollection<object>)instance).Add(item);
	}

	private void VectorAdd_58_IList(object instance, object item)
	{
		ICollection<TreeViewNode> obj = (ICollection<TreeViewNode>)instance;
		TreeViewNode item2 = (TreeViewNode)item;
		obj.Add(item2);
	}

	private IXamlType CreateXamlType(int typeIndex)
	{
		XamlSystemBaseType result = null;
		string fullName = _typeNameTable[typeIndex];
		Type type = _typeTable[typeIndex];
		switch (typeIndex)
		{
		case 0:
		{
			XamlUserType xamlUserType35 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.ResourceDictionary"));
			xamlUserType35.Activator = Activate_0_XamlControlsResources;
			xamlUserType35.StaticInitializer = StaticInitializer_0_XamlControlsResources;
			xamlUserType35.DictionaryAdd = MapAdd_0_XamlControlsResources;
			xamlUserType35.AddMemberName("UseCompactResources");
			result = xamlUserType35;
			break;
		}
		case 1:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 2:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 3:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 4:
		{
			XamlUserType xamlUserType34 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.ValueType"));
			xamlUserType34.StaticInitializer = StaticInitializer_4_Color;
			xamlUserType34.AddMemberName("A");
			xamlUserType34.AddMemberName("R");
			xamlUserType34.AddMemberName("G");
			xamlUserType34.AddMemberName("B");
			result = xamlUserType34;
			break;
		}
		case 5:
			result = new XamlUserType(this, fullName, type, GetXamlTypeByName("Object"))
			{
				StaticInitializer = StaticInitializer_5_ValueType
			};
			break;
		case 6:
		{
			XamlUserType xamlUserType33 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.ValueType"));
			xamlUserType33.StaticInitializer = StaticInitializer_6_Byte;
			xamlUserType33.SetIsReturnTypeStub();
			result = xamlUserType33;
			break;
		}
		case 7:
		{
			XamlUserType xamlUserType32 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.Primitives.RangeBase"));
			xamlUserType32.Activator = Activate_7_ProgressBar;
			xamlUserType32.StaticInitializer = StaticInitializer_7_ProgressBar;
			xamlUserType32.AddMemberName("IsIndeterminate");
			xamlUserType32.AddMemberName("ShowError");
			xamlUserType32.AddMemberName("ShowPaused");
			xamlUserType32.AddMemberName("TemplateSettings");
			result = xamlUserType32;
			break;
		}
		case 8:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 9:
		{
			XamlUserType xamlUserType31 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.DependencyObject"));
			xamlUserType31.StaticInitializer = StaticInitializer_9_ProgressBarTemplateSettings;
			xamlUserType31.SetIsReturnTypeStub();
			result = xamlUserType31;
			break;
		}
		case 10:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 11:
		{
			XamlUserType xamlUserType30 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Window"));
			xamlUserType30.StaticInitializer = StaticInitializer_11_ConfirmWindow;
			xamlUserType30.AddMemberName("Result");
			xamlUserType30.SetIsLocalType();
			result = xamlUserType30;
			break;
		}
		case 12:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 13:
		{
			XamlUserType xamlUserType29 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.Threading.Tasks.Task"));
			xamlUserType29.StaticInitializer = StaticInitializer_13_Task;
			xamlUserType29.SetIsReturnTypeStub();
			result = xamlUserType29;
			break;
		}
		case 14:
			result = new XamlUserType(this, fullName, type, GetXamlTypeByName("Object"))
			{
				StaticInitializer = StaticInitializer_14_Task
			};
			break;
		case 15:
		{
			XamlUserType xamlUserType28 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ContentControl"));
			xamlUserType28.Activator = Activate_15_NavigationView;
			xamlUserType28.StaticInitializer = StaticInitializer_15_NavigationView;
			xamlUserType28.AddMemberName("IsBackButtonVisible");
			xamlUserType28.AddMemberName("IsSettingsVisible");
			xamlUserType28.AddMemberName("PaneDisplayMode");
			xamlUserType28.AddMemberName("IsPaneOpen");
			xamlUserType28.AddMemberName("OpenPaneLength");
			xamlUserType28.AddMemberName("MenuItems");
			xamlUserType28.AddMemberName("AlwaysShowHeader");
			xamlUserType28.AddMemberName("AutoSuggestBox");
			xamlUserType28.AddMemberName("CompactModeThresholdWidth");
			xamlUserType28.AddMemberName("CompactPaneLength");
			xamlUserType28.AddMemberName("ContentOverlay");
			xamlUserType28.AddMemberName("DisplayMode");
			xamlUserType28.AddMemberName("ExpandedModeThresholdWidth");
			xamlUserType28.AddMemberName("FooterMenuItems");
			xamlUserType28.AddMemberName("FooterMenuItemsSource");
			xamlUserType28.AddMemberName("Header");
			xamlUserType28.AddMemberName("HeaderTemplate");
			xamlUserType28.AddMemberName("IsBackEnabled");
			xamlUserType28.AddMemberName("IsPaneToggleButtonVisible");
			xamlUserType28.AddMemberName("IsPaneVisible");
			xamlUserType28.AddMemberName("IsTitleBarAutoPaddingEnabled");
			xamlUserType28.AddMemberName("MenuItemContainerStyle");
			xamlUserType28.AddMemberName("MenuItemContainerStyleSelector");
			xamlUserType28.AddMemberName("MenuItemTemplate");
			xamlUserType28.AddMemberName("MenuItemTemplateSelector");
			xamlUserType28.AddMemberName("MenuItemsSource");
			xamlUserType28.AddMemberName("OverflowLabelMode");
			xamlUserType28.AddMemberName("PaneCustomContent");
			xamlUserType28.AddMemberName("PaneFooter");
			xamlUserType28.AddMemberName("PaneHeader");
			xamlUserType28.AddMemberName("PaneTitle");
			xamlUserType28.AddMemberName("PaneToggleButtonStyle");
			xamlUserType28.AddMemberName("SelectedItem");
			xamlUserType28.AddMemberName("SelectionFollowsFocus");
			xamlUserType28.AddMemberName("SettingsItem");
			xamlUserType28.AddMemberName("ShoulderNavigationEnabled");
			xamlUserType28.AddMemberName("TemplateSettings");
			result = xamlUserType28;
			break;
		}
		case 16:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 17:
		{
			XamlUserType xamlUserType27 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.Enum"));
			xamlUserType27.StaticInitializer = StaticInitializer_17_NavigationViewBackButtonVisible;
			xamlUserType27.AddEnumValue("Collapsed", NavigationViewBackButtonVisible.Collapsed);
			xamlUserType27.AddEnumValue("Visible", NavigationViewBackButtonVisible.Visible);
			xamlUserType27.AddEnumValue("Auto", NavigationViewBackButtonVisible.Auto);
			result = xamlUserType27;
			break;
		}
		case 18:
			result = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.ValueType"))
			{
				StaticInitializer = StaticInitializer_18_Enum
			};
			break;
		case 19:
		{
			XamlUserType xamlUserType26 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.Enum"));
			xamlUserType26.StaticInitializer = StaticInitializer_19_NavigationViewPaneDisplayMode;
			xamlUserType26.AddEnumValue("Auto", NavigationViewPaneDisplayMode.Auto);
			xamlUserType26.AddEnumValue("Left", NavigationViewPaneDisplayMode.Left);
			xamlUserType26.AddEnumValue("Top", NavigationViewPaneDisplayMode.Top);
			xamlUserType26.AddEnumValue("LeftCompact", NavigationViewPaneDisplayMode.LeftCompact);
			xamlUserType26.AddEnumValue("LeftMinimal", NavigationViewPaneDisplayMode.LeftMinimal);
			result = xamlUserType26;
			break;
		}
		case 20:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 21:
		{
			XamlUserType xamlUserType25 = new XamlUserType(this, fullName, type, null);
			xamlUserType25.StaticInitializer = StaticInitializer_21_IList;
			xamlUserType25.CollectionAdd = VectorAdd_21_IList;
			xamlUserType25.SetIsReturnTypeStub();
			result = xamlUserType25;
			break;
		}
		case 22:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 23:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 24:
		{
			XamlUserType xamlUserType24 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.Enum"));
			xamlUserType24.StaticInitializer = StaticInitializer_24_NavigationViewDisplayMode;
			xamlUserType24.AddEnumValue("Minimal", NavigationViewDisplayMode.Minimal);
			xamlUserType24.AddEnumValue("Compact", NavigationViewDisplayMode.Compact);
			xamlUserType24.AddEnumValue("Expanded", NavigationViewDisplayMode.Expanded);
			result = xamlUserType24;
			break;
		}
		case 25:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 26:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 27:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 28:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 29:
		{
			XamlUserType xamlUserType23 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.Enum"));
			xamlUserType23.StaticInitializer = StaticInitializer_29_NavigationViewOverflowLabelMode;
			xamlUserType23.AddEnumValue("MoreLabel", NavigationViewOverflowLabelMode.MoreLabel);
			xamlUserType23.AddEnumValue("NoLabel", NavigationViewOverflowLabelMode.NoLabel);
			result = xamlUserType23;
			break;
		}
		case 30:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 31:
		{
			XamlUserType xamlUserType22 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.Enum"));
			xamlUserType22.StaticInitializer = StaticInitializer_31_NavigationViewSelectionFollowsFocus;
			xamlUserType22.AddEnumValue("Disabled", NavigationViewSelectionFollowsFocus.Disabled);
			xamlUserType22.AddEnumValue("Enabled", NavigationViewSelectionFollowsFocus.Enabled);
			result = xamlUserType22;
			break;
		}
		case 32:
		{
			XamlUserType xamlUserType21 = new XamlUserType(this, fullName, type, GetXamlTypeByName("System.Enum"));
			xamlUserType21.StaticInitializer = StaticInitializer_32_NavigationViewShoulderNavigationEnabled;
			xamlUserType21.AddEnumValue("WhenSelectionFollowsFocus", NavigationViewShoulderNavigationEnabled.WhenSelectionFollowsFocus);
			xamlUserType21.AddEnumValue("Always", NavigationViewShoulderNavigationEnabled.Always);
			xamlUserType21.AddEnumValue("Never", NavigationViewShoulderNavigationEnabled.Never);
			result = xamlUserType21;
			break;
		}
		case 33:
		{
			XamlUserType xamlUserType20 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.DependencyObject"));
			xamlUserType20.StaticInitializer = StaticInitializer_33_NavigationViewTemplateSettings;
			xamlUserType20.SetIsReturnTypeStub();
			result = xamlUserType20;
			break;
		}
		case 34:
		{
			XamlUserType xamlUserType19 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItemBase"));
			xamlUserType19.Activator = Activate_34_NavigationViewItem;
			xamlUserType19.StaticInitializer = StaticInitializer_34_NavigationViewItem;
			xamlUserType19.AddMemberName("Icon");
			xamlUserType19.AddMemberName("CompactPaneLength");
			xamlUserType19.AddMemberName("HasUnrealizedChildren");
			xamlUserType19.AddMemberName("InfoBadge");
			xamlUserType19.AddMemberName("IsChildSelected");
			xamlUserType19.AddMemberName("IsExpanded");
			xamlUserType19.AddMemberName("MenuItems");
			xamlUserType19.AddMemberName("MenuItemsSource");
			xamlUserType19.AddMemberName("SelectsOnInvoked");
			result = xamlUserType19;
			break;
		}
		case 35:
		{
			XamlUserType xamlUserType18 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ContentControl"));
			xamlUserType18.StaticInitializer = StaticInitializer_35_NavigationViewItemBase;
			xamlUserType18.AddMemberName("IsSelected");
			result = xamlUserType18;
			break;
		}
		case 36:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 37:
		{
			XamlUserType xamlUserType17 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.Control"));
			xamlUserType17.StaticInitializer = StaticInitializer_37_InfoBadge;
			xamlUserType17.SetIsReturnTypeStub();
			result = xamlUserType17;
			break;
		}
		case 38:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 39:
		{
			XamlUserType xamlUserType16 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Window"));
			xamlUserType16.Activator = Activate_39_MainWindow;
			xamlUserType16.StaticInitializer = StaticInitializer_39_MainWindow;
			xamlUserType16.SetIsLocalType();
			result = xamlUserType16;
			break;
		}
		case 40:
		{
			XamlUserType xamlUserType15 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.FrameworkElement"));
			xamlUserType15.Activator = Activate_40_ItemsRepeater;
			xamlUserType15.StaticInitializer = StaticInitializer_40_ItemsRepeater;
			xamlUserType15.SetContentPropertyName("Microsoft.UI.Xaml.Controls.ItemsRepeater.ItemTemplate");
			xamlUserType15.AddMemberName("ItemTemplate");
			xamlUserType15.AddMemberName("Background");
			xamlUserType15.AddMemberName("HorizontalCacheLength");
			xamlUserType15.AddMemberName("ItemTransitionProvider");
			xamlUserType15.AddMemberName("ItemsSource");
			xamlUserType15.AddMemberName("ItemsSourceView");
			xamlUserType15.AddMemberName("Layout");
			xamlUserType15.AddMemberName("VerticalCacheLength");
			result = xamlUserType15;
			break;
		}
		case 41:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 42:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 43:
		{
			XamlUserType xamlUserType14 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Object"));
			xamlUserType14.StaticInitializer = StaticInitializer_43_ItemCollectionTransitionProvider;
			xamlUserType14.SetIsReturnTypeStub();
			result = xamlUserType14;
			break;
		}
		case 44:
		{
			XamlUserType xamlUserType13 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Object"));
			xamlUserType13.StaticInitializer = StaticInitializer_44_ItemsSourceView;
			xamlUserType13.SetIsReturnTypeStub();
			result = xamlUserType13;
			break;
		}
		case 45:
		{
			XamlUserType xamlUserType12 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.DependencyObject"));
			xamlUserType12.StaticInitializer = StaticInitializer_45_Layout;
			xamlUserType12.SetIsReturnTypeStub();
			result = xamlUserType12;
			break;
		}
		case 46:
		{
			XamlUserType xamlUserType11 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.Control"));
			xamlUserType11.Activator = Activate_46_ProgressRing;
			xamlUserType11.StaticInitializer = StaticInitializer_46_ProgressRing;
			xamlUserType11.AddMemberName("IsActive");
			xamlUserType11.AddMemberName("IsIndeterminate");
			xamlUserType11.AddMemberName("Maximum");
			xamlUserType11.AddMemberName("Minimum");
			xamlUserType11.AddMemberName("TemplateSettings");
			xamlUserType11.AddMemberName("Value");
			result = xamlUserType11;
			break;
		}
		case 47:
		{
			XamlUserType xamlUserType10 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.DependencyObject"));
			xamlUserType10.StaticInitializer = StaticInitializer_47_ProgressRingTemplateSettings;
			xamlUserType10.SetIsReturnTypeStub();
			result = xamlUserType10;
			break;
		}
		case 48:
		{
			XamlUserType xamlUserType9 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Window"));
			xamlUserType9.Activator = Activate_48_SendPopupWindow;
			xamlUserType9.StaticInitializer = StaticInitializer_48_SendPopupWindow;
			xamlUserType9.SetIsLocalType();
			result = xamlUserType9;
			break;
		}
		case 49:
		{
			XamlUserType xamlUserType8 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Window"));
			xamlUserType8.StaticInitializer = StaticInitializer_49_ToastWindow;
			xamlUserType8.SetIsLocalType();
			result = xamlUserType8;
			break;
		}
		case 50:
		{
			XamlUserType xamlUserType7 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Window"));
			xamlUserType7.StaticInitializer = StaticInitializer_50_TransferCardWindow;
			xamlUserType7.SetIsLocalType();
			result = xamlUserType7;
			break;
		}
		case 51:
		{
			XamlUserType xamlUserType6 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.Page"));
			xamlUserType6.Activator = Activate_51_HistoryPage;
			xamlUserType6.StaticInitializer = StaticInitializer_51_HistoryPage;
			xamlUserType6.SetIsLocalType();
			result = xamlUserType6;
			break;
		}
		case 52:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 53:
			result = new XamlSystemBaseType(fullName, type);
			break;
		case 54:
		{
			XamlUserType xamlUserType5 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.Page"));
			xamlUserType5.Activator = Activate_54_ReceivePage;
			xamlUserType5.StaticInitializer = StaticInitializer_54_ReceivePage;
			xamlUserType5.SetIsLocalType();
			result = xamlUserType5;
			break;
		}
		case 55:
		{
			XamlUserType xamlUserType4 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.Page"));
			xamlUserType4.Activator = Activate_55_SendPage;
			xamlUserType4.StaticInitializer = StaticInitializer_55_SendPage;
			xamlUserType4.SetIsLocalType();
			result = xamlUserType4;
			break;
		}
		case 56:
		{
			XamlUserType xamlUserType3 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.Controls.Page"));
			xamlUserType3.Activator = Activate_56_SettingsPage;
			xamlUserType3.StaticInitializer = StaticInitializer_56_SettingsPage;
			xamlUserType3.SetIsLocalType();
			result = xamlUserType3;
			break;
		}
		case 57:
		{
			XamlUserType xamlUserType2 = new XamlUserType(this, fullName, type, GetXamlTypeByName("Microsoft.UI.Xaml.DependencyObject"));
			xamlUserType2.Activator = Activate_57_TreeViewNode;
			xamlUserType2.StaticInitializer = StaticInitializer_57_TreeViewNode;
			xamlUserType2.AddMemberName("Children");
			xamlUserType2.AddMemberName("Content");
			xamlUserType2.AddMemberName("Depth");
			xamlUserType2.AddMemberName("HasChildren");
			xamlUserType2.AddMemberName("HasUnrealizedChildren");
			xamlUserType2.AddMemberName("IsExpanded");
			xamlUserType2.AddMemberName("Parent");
			xamlUserType2.SetIsBindable();
			result = xamlUserType2;
			break;
		}
		case 58:
		{
			XamlUserType xamlUserType = new XamlUserType(this, fullName, type, null);
			xamlUserType.StaticInitializer = StaticInitializer_58_IList;
			xamlUserType.CollectionAdd = VectorAdd_58_IList;
			xamlUserType.SetIsReturnTypeStub();
			result = xamlUserType;
			break;
		}
		case 59:
			result = new XamlSystemBaseType(fullName, type);
			break;
		}
		return result;
	}

	private IXamlType CheckOtherMetadataProvidersForName(string typeName)
	{
		IXamlType xamlType = null;
		IXamlType result = null;
		foreach (IXamlMetadataProvider otherProvider in OtherProviders)
		{
			xamlType = otherProvider.GetXamlType(typeName);
			if (xamlType != null)
			{
				if (xamlType.IsConstructible)
				{
					return xamlType;
				}
				result = xamlType;
			}
		}
		return result;
	}

	private IXamlType CheckOtherMetadataProvidersForType(Type type)
	{
		IXamlType xamlType = null;
		IXamlType result = null;
		foreach (IXamlMetadataProvider otherProvider in OtherProviders)
		{
			xamlType = otherProvider.GetXamlType(type);
			if (xamlType != null)
			{
				if (xamlType.IsConstructible)
				{
					return xamlType;
				}
				result = xamlType;
			}
		}
		return result;
	}

	private object get_0_XamlControlsResources_UseCompactResources(object instance)
	{
		return ((XamlControlsResources)instance).UseCompactResources;
	}

	private void set_0_XamlControlsResources_UseCompactResources(object instance, object Value)
	{
		((XamlControlsResources)instance).UseCompactResources = (bool)Value;
	}

	private object get_1_Color_A(object instance)
	{
		return ((Color)instance).A;
	}

	private void set_1_Color_A(object instance, object Value)
	{
		Color color = (Color)instance;
		color.A = (byte)Value;
	}

	private object get_2_Color_R(object instance)
	{
		return ((Color)instance).R;
	}

	private void set_2_Color_R(object instance, object Value)
	{
		Color color = (Color)instance;
		color.R = (byte)Value;
	}

	private object get_3_Color_G(object instance)
	{
		return ((Color)instance).G;
	}

	private void set_3_Color_G(object instance, object Value)
	{
		Color color = (Color)instance;
		color.G = (byte)Value;
	}

	private object get_4_Color_B(object instance)
	{
		return ((Color)instance).B;
	}

	private void set_4_Color_B(object instance, object Value)
	{
		Color color = (Color)instance;
		color.B = (byte)Value;
	}

	private object get_5_ProgressBar_IsIndeterminate(object instance)
	{
		return ((ProgressBar)instance).IsIndeterminate;
	}

	private void set_5_ProgressBar_IsIndeterminate(object instance, object Value)
	{
		((ProgressBar)instance).IsIndeterminate = (bool)Value;
	}

	private object get_6_ProgressBar_ShowError(object instance)
	{
		return ((ProgressBar)instance).ShowError;
	}

	private void set_6_ProgressBar_ShowError(object instance, object Value)
	{
		((ProgressBar)instance).ShowError = (bool)Value;
	}

	private object get_7_ProgressBar_ShowPaused(object instance)
	{
		return ((ProgressBar)instance).ShowPaused;
	}

	private void set_7_ProgressBar_ShowPaused(object instance, object Value)
	{
		((ProgressBar)instance).ShowPaused = (bool)Value;
	}

	private object get_8_ProgressBar_TemplateSettings(object instance)
	{
		return ((ProgressBar)instance).TemplateSettings;
	}

	private object get_9_ConfirmWindow_Result(object instance)
	{
		return ((ConfirmWindow)instance).Result;
	}

	private object get_10_NavigationView_IsBackButtonVisible(object instance)
	{
		return ((NavigationView)instance).IsBackButtonVisible;
	}

	private void set_10_NavigationView_IsBackButtonVisible(object instance, object Value)
	{
		((NavigationView)instance).IsBackButtonVisible = (NavigationViewBackButtonVisible)Value;
	}

	private object get_11_NavigationView_IsSettingsVisible(object instance)
	{
		return ((NavigationView)instance).IsSettingsVisible;
	}

	private void set_11_NavigationView_IsSettingsVisible(object instance, object Value)
	{
		((NavigationView)instance).IsSettingsVisible = (bool)Value;
	}

	private object get_12_NavigationView_PaneDisplayMode(object instance)
	{
		return ((NavigationView)instance).PaneDisplayMode;
	}

	private void set_12_NavigationView_PaneDisplayMode(object instance, object Value)
	{
		((NavigationView)instance).PaneDisplayMode = (NavigationViewPaneDisplayMode)Value;
	}

	private object get_13_NavigationView_IsPaneOpen(object instance)
	{
		return ((NavigationView)instance).IsPaneOpen;
	}

	private void set_13_NavigationView_IsPaneOpen(object instance, object Value)
	{
		((NavigationView)instance).IsPaneOpen = (bool)Value;
	}

	private object get_14_NavigationView_OpenPaneLength(object instance)
	{
		return ((NavigationView)instance).OpenPaneLength;
	}

	private void set_14_NavigationView_OpenPaneLength(object instance, object Value)
	{
		((NavigationView)instance).OpenPaneLength = (double)Value;
	}

	private object get_15_NavigationView_MenuItems(object instance)
	{
		return ((NavigationView)instance).MenuItems;
	}

	private object get_16_NavigationView_AlwaysShowHeader(object instance)
	{
		return ((NavigationView)instance).AlwaysShowHeader;
	}

	private void set_16_NavigationView_AlwaysShowHeader(object instance, object Value)
	{
		((NavigationView)instance).AlwaysShowHeader = (bool)Value;
	}

	private object get_17_NavigationView_AutoSuggestBox(object instance)
	{
		return ((NavigationView)instance).AutoSuggestBox;
	}

	private void set_17_NavigationView_AutoSuggestBox(object instance, object Value)
	{
		((NavigationView)instance).AutoSuggestBox = (AutoSuggestBox)Value;
	}

	private object get_18_NavigationView_CompactModeThresholdWidth(object instance)
	{
		return ((NavigationView)instance).CompactModeThresholdWidth;
	}

	private void set_18_NavigationView_CompactModeThresholdWidth(object instance, object Value)
	{
		((NavigationView)instance).CompactModeThresholdWidth = (double)Value;
	}

	private object get_19_NavigationView_CompactPaneLength(object instance)
	{
		return ((NavigationView)instance).CompactPaneLength;
	}

	private void set_19_NavigationView_CompactPaneLength(object instance, object Value)
	{
		((NavigationView)instance).CompactPaneLength = (double)Value;
	}

	private object get_20_NavigationView_ContentOverlay(object instance)
	{
		return ((NavigationView)instance).ContentOverlay;
	}

	private void set_20_NavigationView_ContentOverlay(object instance, object Value)
	{
		((NavigationView)instance).ContentOverlay = (UIElement)Value;
	}

	private object get_21_NavigationView_DisplayMode(object instance)
	{
		return ((NavigationView)instance).DisplayMode;
	}

	private object get_22_NavigationView_ExpandedModeThresholdWidth(object instance)
	{
		return ((NavigationView)instance).ExpandedModeThresholdWidth;
	}

	private void set_22_NavigationView_ExpandedModeThresholdWidth(object instance, object Value)
	{
		((NavigationView)instance).ExpandedModeThresholdWidth = (double)Value;
	}

	private object get_23_NavigationView_FooterMenuItems(object instance)
	{
		return ((NavigationView)instance).FooterMenuItems;
	}

	private object get_24_NavigationView_FooterMenuItemsSource(object instance)
	{
		return ((NavigationView)instance).FooterMenuItemsSource;
	}

	private void set_24_NavigationView_FooterMenuItemsSource(object instance, object Value)
	{
		((NavigationView)instance).FooterMenuItemsSource = Value;
	}

	private object get_25_NavigationView_Header(object instance)
	{
		return ((NavigationView)instance).Header;
	}

	private void set_25_NavigationView_Header(object instance, object Value)
	{
		((NavigationView)instance).Header = Value;
	}

	private object get_26_NavigationView_HeaderTemplate(object instance)
	{
		return ((NavigationView)instance).HeaderTemplate;
	}

	private void set_26_NavigationView_HeaderTemplate(object instance, object Value)
	{
		((NavigationView)instance).HeaderTemplate = (DataTemplate)Value;
	}

	private object get_27_NavigationView_IsBackEnabled(object instance)
	{
		return ((NavigationView)instance).IsBackEnabled;
	}

	private void set_27_NavigationView_IsBackEnabled(object instance, object Value)
	{
		((NavigationView)instance).IsBackEnabled = (bool)Value;
	}

	private object get_28_NavigationView_IsPaneToggleButtonVisible(object instance)
	{
		return ((NavigationView)instance).IsPaneToggleButtonVisible;
	}

	private void set_28_NavigationView_IsPaneToggleButtonVisible(object instance, object Value)
	{
		((NavigationView)instance).IsPaneToggleButtonVisible = (bool)Value;
	}

	private object get_29_NavigationView_IsPaneVisible(object instance)
	{
		return ((NavigationView)instance).IsPaneVisible;
	}

	private void set_29_NavigationView_IsPaneVisible(object instance, object Value)
	{
		((NavigationView)instance).IsPaneVisible = (bool)Value;
	}

	private object get_30_NavigationView_IsTitleBarAutoPaddingEnabled(object instance)
	{
		return ((NavigationView)instance).IsTitleBarAutoPaddingEnabled;
	}

	private void set_30_NavigationView_IsTitleBarAutoPaddingEnabled(object instance, object Value)
	{
		((NavigationView)instance).IsTitleBarAutoPaddingEnabled = (bool)Value;
	}

	private object get_31_NavigationView_MenuItemContainerStyle(object instance)
	{
		return ((NavigationView)instance).MenuItemContainerStyle;
	}

	private void set_31_NavigationView_MenuItemContainerStyle(object instance, object Value)
	{
		((NavigationView)instance).MenuItemContainerStyle = (Style)Value;
	}

	private object get_32_NavigationView_MenuItemContainerStyleSelector(object instance)
	{
		return ((NavigationView)instance).MenuItemContainerStyleSelector;
	}

	private void set_32_NavigationView_MenuItemContainerStyleSelector(object instance, object Value)
	{
		((NavigationView)instance).MenuItemContainerStyleSelector = (StyleSelector)Value;
	}

	private object get_33_NavigationView_MenuItemTemplate(object instance)
	{
		return ((NavigationView)instance).MenuItemTemplate;
	}

	private void set_33_NavigationView_MenuItemTemplate(object instance, object Value)
	{
		((NavigationView)instance).MenuItemTemplate = (DataTemplate)Value;
	}

	private object get_34_NavigationView_MenuItemTemplateSelector(object instance)
	{
		return ((NavigationView)instance).MenuItemTemplateSelector;
	}

	private void set_34_NavigationView_MenuItemTemplateSelector(object instance, object Value)
	{
		((NavigationView)instance).MenuItemTemplateSelector = (DataTemplateSelector)Value;
	}

	private object get_35_NavigationView_MenuItemsSource(object instance)
	{
		return ((NavigationView)instance).MenuItemsSource;
	}

	private void set_35_NavigationView_MenuItemsSource(object instance, object Value)
	{
		((NavigationView)instance).MenuItemsSource = Value;
	}

	private object get_36_NavigationView_OverflowLabelMode(object instance)
	{
		return ((NavigationView)instance).OverflowLabelMode;
	}

	private void set_36_NavigationView_OverflowLabelMode(object instance, object Value)
	{
		((NavigationView)instance).OverflowLabelMode = (NavigationViewOverflowLabelMode)Value;
	}

	private object get_37_NavigationView_PaneCustomContent(object instance)
	{
		return ((NavigationView)instance).PaneCustomContent;
	}

	private void set_37_NavigationView_PaneCustomContent(object instance, object Value)
	{
		((NavigationView)instance).PaneCustomContent = (UIElement)Value;
	}

	private object get_38_NavigationView_PaneFooter(object instance)
	{
		return ((NavigationView)instance).PaneFooter;
	}

	private void set_38_NavigationView_PaneFooter(object instance, object Value)
	{
		((NavigationView)instance).PaneFooter = (UIElement)Value;
	}

	private object get_39_NavigationView_PaneHeader(object instance)
	{
		return ((NavigationView)instance).PaneHeader;
	}

	private void set_39_NavigationView_PaneHeader(object instance, object Value)
	{
		((NavigationView)instance).PaneHeader = (UIElement)Value;
	}

	private object get_40_NavigationView_PaneTitle(object instance)
	{
		return ((NavigationView)instance).PaneTitle;
	}

	private void set_40_NavigationView_PaneTitle(object instance, object Value)
	{
		((NavigationView)instance).PaneTitle = (string)Value;
	}

	private object get_41_NavigationView_PaneToggleButtonStyle(object instance)
	{
		return ((NavigationView)instance).PaneToggleButtonStyle;
	}

	private void set_41_NavigationView_PaneToggleButtonStyle(object instance, object Value)
	{
		((NavigationView)instance).PaneToggleButtonStyle = (Style)Value;
	}

	private object get_42_NavigationView_SelectedItem(object instance)
	{
		return ((NavigationView)instance).SelectedItem;
	}

	private void set_42_NavigationView_SelectedItem(object instance, object Value)
	{
		((NavigationView)instance).SelectedItem = Value;
	}

	private object get_43_NavigationView_SelectionFollowsFocus(object instance)
	{
		return ((NavigationView)instance).SelectionFollowsFocus;
	}

	private void set_43_NavigationView_SelectionFollowsFocus(object instance, object Value)
	{
		((NavigationView)instance).SelectionFollowsFocus = (NavigationViewSelectionFollowsFocus)Value;
	}

	private object get_44_NavigationView_SettingsItem(object instance)
	{
		return ((NavigationView)instance).SettingsItem;
	}

	private object get_45_NavigationView_ShoulderNavigationEnabled(object instance)
	{
		return ((NavigationView)instance).ShoulderNavigationEnabled;
	}

	private void set_45_NavigationView_ShoulderNavigationEnabled(object instance, object Value)
	{
		((NavigationView)instance).ShoulderNavigationEnabled = (NavigationViewShoulderNavigationEnabled)Value;
	}

	private object get_46_NavigationView_TemplateSettings(object instance)
	{
		return ((NavigationView)instance).TemplateSettings;
	}

	private object get_47_NavigationViewItemBase_IsSelected(object instance)
	{
		return ((NavigationViewItemBase)instance).IsSelected;
	}

	private void set_47_NavigationViewItemBase_IsSelected(object instance, object Value)
	{
		((NavigationViewItemBase)instance).IsSelected = (bool)Value;
	}

	private object get_48_NavigationViewItem_Icon(object instance)
	{
		return ((NavigationViewItem)instance).Icon;
	}

	private void set_48_NavigationViewItem_Icon(object instance, object Value)
	{
		((NavigationViewItem)instance).Icon = (IconElement)Value;
	}

	private object get_49_NavigationViewItem_CompactPaneLength(object instance)
	{
		return ((NavigationViewItem)instance).CompactPaneLength;
	}

	private object get_50_NavigationViewItem_HasUnrealizedChildren(object instance)
	{
		return ((NavigationViewItem)instance).HasUnrealizedChildren;
	}

	private void set_50_NavigationViewItem_HasUnrealizedChildren(object instance, object Value)
	{
		((NavigationViewItem)instance).HasUnrealizedChildren = (bool)Value;
	}

	private object get_51_NavigationViewItem_InfoBadge(object instance)
	{
		return ((NavigationViewItem)instance).InfoBadge;
	}

	private void set_51_NavigationViewItem_InfoBadge(object instance, object Value)
	{
		((NavigationViewItem)instance).InfoBadge = (InfoBadge)Value;
	}

	private object get_52_NavigationViewItem_IsChildSelected(object instance)
	{
		return ((NavigationViewItem)instance).IsChildSelected;
	}

	private void set_52_NavigationViewItem_IsChildSelected(object instance, object Value)
	{
		((NavigationViewItem)instance).IsChildSelected = (bool)Value;
	}

	private object get_53_NavigationViewItem_IsExpanded(object instance)
	{
		return ((NavigationViewItem)instance).IsExpanded;
	}

	private void set_53_NavigationViewItem_IsExpanded(object instance, object Value)
	{
		((NavigationViewItem)instance).IsExpanded = (bool)Value;
	}

	private object get_54_NavigationViewItem_MenuItems(object instance)
	{
		return ((NavigationViewItem)instance).MenuItems;
	}

	private object get_55_NavigationViewItem_MenuItemsSource(object instance)
	{
		return ((NavigationViewItem)instance).MenuItemsSource;
	}

	private void set_55_NavigationViewItem_MenuItemsSource(object instance, object Value)
	{
		((NavigationViewItem)instance).MenuItemsSource = Value;
	}

	private object get_56_NavigationViewItem_SelectsOnInvoked(object instance)
	{
		return ((NavigationViewItem)instance).SelectsOnInvoked;
	}

	private void set_56_NavigationViewItem_SelectsOnInvoked(object instance, object Value)
	{
		((NavigationViewItem)instance).SelectsOnInvoked = (bool)Value;
	}

	private object get_57_ItemsRepeater_ItemTemplate(object instance)
	{
		return ((ItemsRepeater)instance).ItemTemplate;
	}

	private void set_57_ItemsRepeater_ItemTemplate(object instance, object Value)
	{
		((ItemsRepeater)instance).ItemTemplate = Value;
	}

	private object get_58_ItemsRepeater_Background(object instance)
	{
		return ((ItemsRepeater)instance).Background;
	}

	private void set_58_ItemsRepeater_Background(object instance, object Value)
	{
		((ItemsRepeater)instance).Background = (Brush)Value;
	}

	private object get_59_ItemsRepeater_HorizontalCacheLength(object instance)
	{
		return ((ItemsRepeater)instance).HorizontalCacheLength;
	}

	private void set_59_ItemsRepeater_HorizontalCacheLength(object instance, object Value)
	{
		((ItemsRepeater)instance).HorizontalCacheLength = (double)Value;
	}

	private object get_60_ItemsRepeater_ItemTransitionProvider(object instance)
	{
		return ((ItemsRepeater)instance).ItemTransitionProvider;
	}

	private void set_60_ItemsRepeater_ItemTransitionProvider(object instance, object Value)
	{
		((ItemsRepeater)instance).ItemTransitionProvider = (ItemCollectionTransitionProvider)Value;
	}

	private object get_61_ItemsRepeater_ItemsSource(object instance)
	{
		return ((ItemsRepeater)instance).ItemsSource;
	}

	private void set_61_ItemsRepeater_ItemsSource(object instance, object Value)
	{
		((ItemsRepeater)instance).ItemsSource = Value;
	}

	private object get_62_ItemsRepeater_ItemsSourceView(object instance)
	{
		return ((ItemsRepeater)instance).ItemsSourceView;
	}

	private object get_63_ItemsRepeater_Layout(object instance)
	{
		return ((ItemsRepeater)instance).Layout;
	}

	private void set_63_ItemsRepeater_Layout(object instance, object Value)
	{
		((ItemsRepeater)instance).Layout = (Layout)Value;
	}

	private object get_64_ItemsRepeater_VerticalCacheLength(object instance)
	{
		return ((ItemsRepeater)instance).VerticalCacheLength;
	}

	private void set_64_ItemsRepeater_VerticalCacheLength(object instance, object Value)
	{
		((ItemsRepeater)instance).VerticalCacheLength = (double)Value;
	}

	private object get_65_ProgressRing_IsActive(object instance)
	{
		return ((ProgressRing)instance).IsActive;
	}

	private void set_65_ProgressRing_IsActive(object instance, object Value)
	{
		((ProgressRing)instance).IsActive = (bool)Value;
	}

	private object get_66_ProgressRing_IsIndeterminate(object instance)
	{
		return ((ProgressRing)instance).IsIndeterminate;
	}

	private void set_66_ProgressRing_IsIndeterminate(object instance, object Value)
	{
		((ProgressRing)instance).IsIndeterminate = (bool)Value;
	}

	private object get_67_ProgressRing_Maximum(object instance)
	{
		return ((ProgressRing)instance).Maximum;
	}

	private void set_67_ProgressRing_Maximum(object instance, object Value)
	{
		((ProgressRing)instance).Maximum = (double)Value;
	}

	private object get_68_ProgressRing_Minimum(object instance)
	{
		return ((ProgressRing)instance).Minimum;
	}

	private void set_68_ProgressRing_Minimum(object instance, object Value)
	{
		((ProgressRing)instance).Minimum = (double)Value;
	}

	private object get_69_ProgressRing_TemplateSettings(object instance)
	{
		return ((ProgressRing)instance).TemplateSettings;
	}

	private object get_70_ProgressRing_Value(object instance)
	{
		return ((ProgressRing)instance).Value;
	}

	private void set_70_ProgressRing_Value(object instance, object Value)
	{
		((ProgressRing)instance).Value = (double)Value;
	}

	private object get_71_TreeViewNode_Children(object instance)
	{
		return ((TreeViewNode)instance).Children;
	}

	private object get_72_TreeViewNode_Content(object instance)
	{
		return ((TreeViewNode)instance).Content;
	}

	private void set_72_TreeViewNode_Content(object instance, object Value)
	{
		((TreeViewNode)instance).Content = Value;
	}

	private object get_73_TreeViewNode_Depth(object instance)
	{
		return ((TreeViewNode)instance).Depth;
	}

	private object get_74_TreeViewNode_HasChildren(object instance)
	{
		return ((TreeViewNode)instance).HasChildren;
	}

	private object get_75_TreeViewNode_HasUnrealizedChildren(object instance)
	{
		return ((TreeViewNode)instance).HasUnrealizedChildren;
	}

	private void set_75_TreeViewNode_HasUnrealizedChildren(object instance, object Value)
	{
		((TreeViewNode)instance).HasUnrealizedChildren = (bool)Value;
	}

	private object get_76_TreeViewNode_IsExpanded(object instance)
	{
		return ((TreeViewNode)instance).IsExpanded;
	}

	private void set_76_TreeViewNode_IsExpanded(object instance, object Value)
	{
		((TreeViewNode)instance).IsExpanded = (bool)Value;
	}

	private object get_77_TreeViewNode_Parent(object instance)
	{
		return ((TreeViewNode)instance).Parent;
	}

	private IXamlMember CreateXamlMember(string longMemberName)
	{
		XamlMember xamlMember = null;
		switch (longMemberName)
		{
		case "Microsoft.UI.Xaml.Controls.XamlControlsResources.UseCompactResources":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.XamlControlsResources");
			xamlMember = new XamlMember(this, "UseCompactResources", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_0_XamlControlsResources_UseCompactResources;
			xamlMember.Setter = set_0_XamlControlsResources_UseCompactResources;
			break;
		case "Windows.UI.Color.A":
			_ = (XamlUserType)GetXamlTypeByName("Windows.UI.Color");
			xamlMember = new XamlMember(this, "A", "Byte");
			xamlMember.Getter = get_1_Color_A;
			xamlMember.Setter = set_1_Color_A;
			break;
		case "Windows.UI.Color.R":
			_ = (XamlUserType)GetXamlTypeByName("Windows.UI.Color");
			xamlMember = new XamlMember(this, "R", "Byte");
			xamlMember.Getter = get_2_Color_R;
			xamlMember.Setter = set_2_Color_R;
			break;
		case "Windows.UI.Color.G":
			_ = (XamlUserType)GetXamlTypeByName("Windows.UI.Color");
			xamlMember = new XamlMember(this, "G", "Byte");
			xamlMember.Getter = get_3_Color_G;
			xamlMember.Setter = set_3_Color_G;
			break;
		case "Windows.UI.Color.B":
			_ = (XamlUserType)GetXamlTypeByName("Windows.UI.Color");
			xamlMember = new XamlMember(this, "B", "Byte");
			xamlMember.Getter = get_4_Color_B;
			xamlMember.Setter = set_4_Color_B;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressBar.IsIndeterminate":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressBar");
			xamlMember = new XamlMember(this, "IsIndeterminate", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_5_ProgressBar_IsIndeterminate;
			xamlMember.Setter = set_5_ProgressBar_IsIndeterminate;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressBar.ShowError":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressBar");
			xamlMember = new XamlMember(this, "ShowError", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_6_ProgressBar_ShowError;
			xamlMember.Setter = set_6_ProgressBar_ShowError;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressBar.ShowPaused":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressBar");
			xamlMember = new XamlMember(this, "ShowPaused", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_7_ProgressBar_ShowPaused;
			xamlMember.Setter = set_7_ProgressBar_ShowPaused;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressBar.TemplateSettings":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressBar");
			xamlMember = new XamlMember(this, "TemplateSettings", "Microsoft.UI.Xaml.Controls.ProgressBarTemplateSettings");
			xamlMember.Getter = get_8_ProgressBar_TemplateSettings;
			xamlMember.SetIsReadOnly();
			break;
		case "HuaweiShare.ConfirmWindow.Result":
			_ = (XamlUserType)GetXamlTypeByName("HuaweiShare.ConfirmWindow");
			xamlMember = new XamlMember(this, "Result", "System.Threading.Tasks.Task`1<Boolean>");
			xamlMember.Getter = get_9_ConfirmWindow_Result;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.IsBackButtonVisible":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "IsBackButtonVisible", "Microsoft.UI.Xaml.Controls.NavigationViewBackButtonVisible");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_10_NavigationView_IsBackButtonVisible;
			xamlMember.Setter = set_10_NavigationView_IsBackButtonVisible;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.IsSettingsVisible":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "IsSettingsVisible", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_11_NavigationView_IsSettingsVisible;
			xamlMember.Setter = set_11_NavigationView_IsSettingsVisible;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.PaneDisplayMode":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "PaneDisplayMode", "Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_12_NavigationView_PaneDisplayMode;
			xamlMember.Setter = set_12_NavigationView_PaneDisplayMode;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.IsPaneOpen":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "IsPaneOpen", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_13_NavigationView_IsPaneOpen;
			xamlMember.Setter = set_13_NavigationView_IsPaneOpen;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.OpenPaneLength":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "OpenPaneLength", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_14_NavigationView_OpenPaneLength;
			xamlMember.Setter = set_14_NavigationView_OpenPaneLength;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.MenuItems":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "MenuItems", "System.Collections.Generic.IList`1<Object>");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_15_NavigationView_MenuItems;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.AlwaysShowHeader":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "AlwaysShowHeader", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_16_NavigationView_AlwaysShowHeader;
			xamlMember.Setter = set_16_NavigationView_AlwaysShowHeader;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.AutoSuggestBox":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "AutoSuggestBox", "Microsoft.UI.Xaml.Controls.AutoSuggestBox");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_17_NavigationView_AutoSuggestBox;
			xamlMember.Setter = set_17_NavigationView_AutoSuggestBox;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.CompactModeThresholdWidth":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "CompactModeThresholdWidth", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_18_NavigationView_CompactModeThresholdWidth;
			xamlMember.Setter = set_18_NavigationView_CompactModeThresholdWidth;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.CompactPaneLength":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "CompactPaneLength", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_19_NavigationView_CompactPaneLength;
			xamlMember.Setter = set_19_NavigationView_CompactPaneLength;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.ContentOverlay":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "ContentOverlay", "Microsoft.UI.Xaml.UIElement");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_20_NavigationView_ContentOverlay;
			xamlMember.Setter = set_20_NavigationView_ContentOverlay;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.DisplayMode":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "DisplayMode", "Microsoft.UI.Xaml.Controls.NavigationViewDisplayMode");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_21_NavigationView_DisplayMode;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.ExpandedModeThresholdWidth":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "ExpandedModeThresholdWidth", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_22_NavigationView_ExpandedModeThresholdWidth;
			xamlMember.Setter = set_22_NavigationView_ExpandedModeThresholdWidth;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.FooterMenuItems":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "FooterMenuItems", "System.Collections.Generic.IList`1<Object>");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_23_NavigationView_FooterMenuItems;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.FooterMenuItemsSource":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "FooterMenuItemsSource", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_24_NavigationView_FooterMenuItemsSource;
			xamlMember.Setter = set_24_NavigationView_FooterMenuItemsSource;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.Header":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "Header", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_25_NavigationView_Header;
			xamlMember.Setter = set_25_NavigationView_Header;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.HeaderTemplate":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "HeaderTemplate", "Microsoft.UI.Xaml.DataTemplate");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_26_NavigationView_HeaderTemplate;
			xamlMember.Setter = set_26_NavigationView_HeaderTemplate;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.IsBackEnabled":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "IsBackEnabled", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_27_NavigationView_IsBackEnabled;
			xamlMember.Setter = set_27_NavigationView_IsBackEnabled;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.IsPaneToggleButtonVisible":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "IsPaneToggleButtonVisible", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_28_NavigationView_IsPaneToggleButtonVisible;
			xamlMember.Setter = set_28_NavigationView_IsPaneToggleButtonVisible;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.IsPaneVisible":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "IsPaneVisible", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_29_NavigationView_IsPaneVisible;
			xamlMember.Setter = set_29_NavigationView_IsPaneVisible;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.IsTitleBarAutoPaddingEnabled":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "IsTitleBarAutoPaddingEnabled", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_30_NavigationView_IsTitleBarAutoPaddingEnabled;
			xamlMember.Setter = set_30_NavigationView_IsTitleBarAutoPaddingEnabled;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.MenuItemContainerStyle":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "MenuItemContainerStyle", "Microsoft.UI.Xaml.Style");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_31_NavigationView_MenuItemContainerStyle;
			xamlMember.Setter = set_31_NavigationView_MenuItemContainerStyle;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.MenuItemContainerStyleSelector":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "MenuItemContainerStyleSelector", "Microsoft.UI.Xaml.Controls.StyleSelector");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_32_NavigationView_MenuItemContainerStyleSelector;
			xamlMember.Setter = set_32_NavigationView_MenuItemContainerStyleSelector;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.MenuItemTemplate":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "MenuItemTemplate", "Microsoft.UI.Xaml.DataTemplate");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_33_NavigationView_MenuItemTemplate;
			xamlMember.Setter = set_33_NavigationView_MenuItemTemplate;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.MenuItemTemplateSelector":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "MenuItemTemplateSelector", "Microsoft.UI.Xaml.Controls.DataTemplateSelector");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_34_NavigationView_MenuItemTemplateSelector;
			xamlMember.Setter = set_34_NavigationView_MenuItemTemplateSelector;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.MenuItemsSource":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "MenuItemsSource", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_35_NavigationView_MenuItemsSource;
			xamlMember.Setter = set_35_NavigationView_MenuItemsSource;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.OverflowLabelMode":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "OverflowLabelMode", "Microsoft.UI.Xaml.Controls.NavigationViewOverflowLabelMode");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_36_NavigationView_OverflowLabelMode;
			xamlMember.Setter = set_36_NavigationView_OverflowLabelMode;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.PaneCustomContent":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "PaneCustomContent", "Microsoft.UI.Xaml.UIElement");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_37_NavigationView_PaneCustomContent;
			xamlMember.Setter = set_37_NavigationView_PaneCustomContent;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.PaneFooter":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "PaneFooter", "Microsoft.UI.Xaml.UIElement");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_38_NavigationView_PaneFooter;
			xamlMember.Setter = set_38_NavigationView_PaneFooter;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.PaneHeader":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "PaneHeader", "Microsoft.UI.Xaml.UIElement");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_39_NavigationView_PaneHeader;
			xamlMember.Setter = set_39_NavigationView_PaneHeader;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.PaneTitle":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "PaneTitle", "String");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_40_NavigationView_PaneTitle;
			xamlMember.Setter = set_40_NavigationView_PaneTitle;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.PaneToggleButtonStyle":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "PaneToggleButtonStyle", "Microsoft.UI.Xaml.Style");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_41_NavigationView_PaneToggleButtonStyle;
			xamlMember.Setter = set_41_NavigationView_PaneToggleButtonStyle;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.SelectedItem":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "SelectedItem", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_42_NavigationView_SelectedItem;
			xamlMember.Setter = set_42_NavigationView_SelectedItem;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.SelectionFollowsFocus":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "SelectionFollowsFocus", "Microsoft.UI.Xaml.Controls.NavigationViewSelectionFollowsFocus");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_43_NavigationView_SelectionFollowsFocus;
			xamlMember.Setter = set_43_NavigationView_SelectionFollowsFocus;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.SettingsItem":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "SettingsItem", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_44_NavigationView_SettingsItem;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.ShoulderNavigationEnabled":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "ShoulderNavigationEnabled", "Microsoft.UI.Xaml.Controls.NavigationViewShoulderNavigationEnabled");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_45_NavigationView_ShoulderNavigationEnabled;
			xamlMember.Setter = set_45_NavigationView_ShoulderNavigationEnabled;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationView.TemplateSettings":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationView");
			xamlMember = new XamlMember(this, "TemplateSettings", "Microsoft.UI.Xaml.Controls.NavigationViewTemplateSettings");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_46_NavigationView_TemplateSettings;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItemBase.IsSelected":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItemBase");
			xamlMember = new XamlMember(this, "IsSelected", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_47_NavigationViewItemBase_IsSelected;
			xamlMember.Setter = set_47_NavigationViewItemBase_IsSelected;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.Icon":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "Icon", "Microsoft.UI.Xaml.Controls.IconElement");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_48_NavigationViewItem_Icon;
			xamlMember.Setter = set_48_NavigationViewItem_Icon;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.CompactPaneLength":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "CompactPaneLength", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_49_NavigationViewItem_CompactPaneLength;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.HasUnrealizedChildren":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "HasUnrealizedChildren", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_50_NavigationViewItem_HasUnrealizedChildren;
			xamlMember.Setter = set_50_NavigationViewItem_HasUnrealizedChildren;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.InfoBadge":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "InfoBadge", "Microsoft.UI.Xaml.Controls.InfoBadge");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_51_NavigationViewItem_InfoBadge;
			xamlMember.Setter = set_51_NavigationViewItem_InfoBadge;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.IsChildSelected":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "IsChildSelected", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_52_NavigationViewItem_IsChildSelected;
			xamlMember.Setter = set_52_NavigationViewItem_IsChildSelected;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.IsExpanded":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "IsExpanded", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_53_NavigationViewItem_IsExpanded;
			xamlMember.Setter = set_53_NavigationViewItem_IsExpanded;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.MenuItems":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "MenuItems", "System.Collections.Generic.IList`1<Object>");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_54_NavigationViewItem_MenuItems;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.MenuItemsSource":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "MenuItemsSource", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_55_NavigationViewItem_MenuItemsSource;
			xamlMember.Setter = set_55_NavigationViewItem_MenuItemsSource;
			break;
		case "Microsoft.UI.Xaml.Controls.NavigationViewItem.SelectsOnInvoked":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.NavigationViewItem");
			xamlMember = new XamlMember(this, "SelectsOnInvoked", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_56_NavigationViewItem_SelectsOnInvoked;
			xamlMember.Setter = set_56_NavigationViewItem_SelectsOnInvoked;
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.ItemTemplate":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "ItemTemplate", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_57_ItemsRepeater_ItemTemplate;
			xamlMember.Setter = set_57_ItemsRepeater_ItemTemplate;
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.Background":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "Background", "Microsoft.UI.Xaml.Media.Brush");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_58_ItemsRepeater_Background;
			xamlMember.Setter = set_58_ItemsRepeater_Background;
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.HorizontalCacheLength":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "HorizontalCacheLength", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_59_ItemsRepeater_HorizontalCacheLength;
			xamlMember.Setter = set_59_ItemsRepeater_HorizontalCacheLength;
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.ItemTransitionProvider":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "ItemTransitionProvider", "Microsoft.UI.Xaml.Controls.ItemCollectionTransitionProvider");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_60_ItemsRepeater_ItemTransitionProvider;
			xamlMember.Setter = set_60_ItemsRepeater_ItemTransitionProvider;
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.ItemsSource":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "ItemsSource", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_61_ItemsRepeater_ItemsSource;
			xamlMember.Setter = set_61_ItemsRepeater_ItemsSource;
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.ItemsSourceView":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "ItemsSourceView", "Microsoft.UI.Xaml.Controls.ItemsSourceView");
			xamlMember.Getter = get_62_ItemsRepeater_ItemsSourceView;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.Layout":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "Layout", "Microsoft.UI.Xaml.Controls.Layout");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_63_ItemsRepeater_Layout;
			xamlMember.Setter = set_63_ItemsRepeater_Layout;
			break;
		case "Microsoft.UI.Xaml.Controls.ItemsRepeater.VerticalCacheLength":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ItemsRepeater");
			xamlMember = new XamlMember(this, "VerticalCacheLength", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_64_ItemsRepeater_VerticalCacheLength;
			xamlMember.Setter = set_64_ItemsRepeater_VerticalCacheLength;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressRing.IsActive":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressRing");
			xamlMember = new XamlMember(this, "IsActive", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_65_ProgressRing_IsActive;
			xamlMember.Setter = set_65_ProgressRing_IsActive;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressRing.IsIndeterminate":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressRing");
			xamlMember = new XamlMember(this, "IsIndeterminate", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_66_ProgressRing_IsIndeterminate;
			xamlMember.Setter = set_66_ProgressRing_IsIndeterminate;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressRing.Maximum":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressRing");
			xamlMember = new XamlMember(this, "Maximum", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_67_ProgressRing_Maximum;
			xamlMember.Setter = set_67_ProgressRing_Maximum;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressRing.Minimum":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressRing");
			xamlMember = new XamlMember(this, "Minimum", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_68_ProgressRing_Minimum;
			xamlMember.Setter = set_68_ProgressRing_Minimum;
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressRing.TemplateSettings":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressRing");
			xamlMember = new XamlMember(this, "TemplateSettings", "Microsoft.UI.Xaml.Controls.ProgressRingTemplateSettings");
			xamlMember.Getter = get_69_ProgressRing_TemplateSettings;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.ProgressRing.Value":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.ProgressRing");
			xamlMember = new XamlMember(this, "Value", "Double");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_70_ProgressRing_Value;
			xamlMember.Setter = set_70_ProgressRing_Value;
			break;
		case "Microsoft.UI.Xaml.Controls.TreeViewNode.Children":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember = new XamlMember(this, "Children", "System.Collections.Generic.IList`1<Microsoft.UI.Xaml.Controls.TreeViewNode>");
			xamlMember.Getter = get_71_TreeViewNode_Children;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.TreeViewNode.Content":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember = new XamlMember(this, "Content", "Object");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_72_TreeViewNode_Content;
			xamlMember.Setter = set_72_TreeViewNode_Content;
			break;
		case "Microsoft.UI.Xaml.Controls.TreeViewNode.Depth":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember = new XamlMember(this, "Depth", "Int32");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_73_TreeViewNode_Depth;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.TreeViewNode.HasChildren":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember = new XamlMember(this, "HasChildren", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_74_TreeViewNode_HasChildren;
			xamlMember.SetIsReadOnly();
			break;
		case "Microsoft.UI.Xaml.Controls.TreeViewNode.HasUnrealizedChildren":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember = new XamlMember(this, "HasUnrealizedChildren", "Boolean");
			xamlMember.Getter = get_75_TreeViewNode_HasUnrealizedChildren;
			xamlMember.Setter = set_75_TreeViewNode_HasUnrealizedChildren;
			break;
		case "Microsoft.UI.Xaml.Controls.TreeViewNode.IsExpanded":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember = new XamlMember(this, "IsExpanded", "Boolean");
			xamlMember.SetIsDependencyProperty();
			xamlMember.Getter = get_76_TreeViewNode_IsExpanded;
			xamlMember.Setter = set_76_TreeViewNode_IsExpanded;
			break;
		case "Microsoft.UI.Xaml.Controls.TreeViewNode.Parent":
			_ = (XamlUserType)GetXamlTypeByName("Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember = new XamlMember(this, "Parent", "Microsoft.UI.Xaml.Controls.TreeViewNode");
			xamlMember.Getter = get_77_TreeViewNode_Parent;
			xamlMember.SetIsReadOnly();
			break;
		}
		return xamlMember;
	}
}
