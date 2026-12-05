using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace HuaweiShare.Services;

public sealed class TrayIcon : IDisposable
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct NOTIFYICONDATA
	{
		public int cbSize;

		public nint hWnd;

		public int uID;

		public int uFlags;

		public int uCallbackMessage;

		public nint hIcon;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string szTip;

		public int dwState;

		public int dwStateMask;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string szInfo;

		public int uTimeoutOrVersion;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
		public string szInfoTitle;

		public int dwInfoFlags;

		public Guid guidItem;

		public nint hBalloonIcon;
	}

	private struct POINT
	{
		public int X;

		public int Y;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct WNDCLASS
	{
		public uint style;

		public nint lpfnWndProc;

		public int cbClsExtra;

		public int cbWndExtra;

		public nint hInstance;

		public nint hIcon;

		public nint hCursor;

		public nint hbrBackground;

		public string? lpszMenuName;

		public string lpszClassName;
	}

	private delegate nint WndProcDelegate(nint hWnd, int msg, nint wParam, nint lParam);

	private const int WM_USER = 1024;

	private const int WM_TRAYICON = 1025;

	private const int WM_LBUTTONDBLCLK = 515;

	private const int WM_RBUTTONUP = 517;

	private const int NIM_ADD = 0;

	private const int NIM_MODIFY = 1;

	private const int NIM_DELETE = 2;

	private const int NIF_MESSAGE = 1;

	private const int NIF_ICON = 2;

	private const int NIF_TIP = 4;

	private const int MF_STRING = 0;

	private const int MF_SEPARATOR = 2048;

	private const int MF_CHECKED = 8;

	private const int MF_GRAYED = 1;

	private const int MF_POPUP = 16;

	private const int TPM_RIGHTBUTTON = 2;

	private const int TPM_RETURNCMD = 256;

	private const int TPM_BOTTOMALIGN = 32;

	private const uint IDI_APPLICATION = 32512u;

	private const uint IMAGE_ICON = 1u;

	private const uint LR_LOADFROMFILE = 16u;

	private static readonly nint HwndBroadcast = new IntPtr(65535);

	private static readonly nint TaskbarCreated = RegisterWindowMessage("TaskbarCreated");

	private readonly WndProcDelegate _wndProc;

	private nint _hwnd;

	private nint _icon;

	private NOTIFYICONDATA _data;

	private bool _disposed;

	private bool _showing;

	private const int CmdShow = 1001;

	private const int CmdReceiveToggle = 1002;

	private const int CmdOpenDest = 1003;

	private const int CmdExit = 1004;

	private const int CmdPickDest = 1005;

	private const int CmdAutoAccept = 1006;

	private const int CmdAutostart = 1007;

	private const int CmdHistoryFile = 1008;

	private const int CmdAbout = 1009;

	private const int CmdRescan = 1010;

	private const int CmdClearTargets = 1011;

	private const int CmdTargetBase = 1100;

	private const int CmdSendFileBase = 1200;

	private const int CmdSendClipBase = 1300;

	private const int CmdSendAll = 1400;

	private const int WM_SETTINGCHANGE = 26;

	public List<DeviceInfo> SelectedTargets { get; } = new List<DeviceInfo>();

	public event Action? ShowRequested;

	public event Action<bool>? ReceiveToggled;

	public event Action? OpenDestRequested;

	public event Action? ExitRequested;

	public event Action? PickDestRequested;

	public event Action? HistoryFileRequested;

	public event Action? AboutRequested;

	public event Action? RescanRequested;

	public event Action<bool>? AutoAcceptToggled;

	public event Action<bool>? AutostartToggled;

	public event Action<DeviceInfo>? SendFilesRequested;

	public event Action<DeviceInfo>? SendClipboardRequested;

	public event Action<List<DeviceInfo>>? SendAllRequested;

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern bool Shell_NotifyIcon(int message, ref NOTIFYICONDATA data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern nint CreateWindowEx(int exStyle, string className, string? windowName, int style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern ushort RegisterClass(ref WNDCLASS wc);

	[DllImport("user32.dll")]
	private static extern nint DefWindowProc(nint hWnd, int msg, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	private static extern bool DestroyWindow(nint hWnd);

	[DllImport("user32.dll")]
	private static extern nint CreatePopupMenu();

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool AppendMenu(nint menu, int flags, nint id, string text);

	[DllImport("user32.dll")]
	private static extern bool DestroyMenu(nint menu);

	[DllImport("user32.dll")]
	private static extern int TrackPopupMenu(nint menu, int flags, int x, int y, int reserved, nint hWnd, nint rect);

	[DllImport("user32.dll")]
	private static extern bool GetCursorPos(out POINT point);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(nint hWnd);

	[DllImport("user32.dll")]
	private static extern nint LoadIcon(nint instance, nint name);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint LoadImage(nint instance, string name, uint type, int cx, int cy, uint load);

	[DllImport("user32.dll")]
	private static extern nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint GetModuleHandle(string? name);

	[DllImport("user32.dll")]
	private static extern int RegisterWindowMessage(string name);

	public TrayIcon(string tooltip, string? iconPath = null)
	{
		_wndProc = WindowProc;
		nint moduleHandle = GetModuleHandle(null);
		WNDCLASS wc = new WNDCLASS
		{
			lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
			hInstance = moduleHandle,
			lpszClassName = "HuaweiShareTrayWindow"
		};
		if (RegisterClass(ref wc) == 0)
		{
			int lastWin32Error = Marshal.GetLastWin32Error();
			if (lastWin32Error != 1410)
			{
				throw new InvalidOperationException($"RegisterClass 失败，Win32 错误 {lastWin32Error}");
			}
		}
		_hwnd = CreateWindowEx(0, wc.lpszClassName, "HuaweiShare", 0, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, moduleHandle, IntPtr.Zero);
		if (_hwnd == IntPtr.Zero)
		{
			throw new InvalidOperationException($"CreateWindowEx 失败，Win32 错误 {Marshal.GetLastWin32Error()}");
		}
		_icon = IntPtr.Zero;
		if (!string.IsNullOrEmpty(iconPath) && File.Exists(iconPath))
		{
			_icon = LoadImage(IntPtr.Zero, iconPath, 1u, 16, 16, 16u);
		}
		if (_icon == IntPtr.Zero)
		{
			_icon = LoadIcon(IntPtr.Zero, 32512);
		}
		_data = new NOTIFYICONDATA
		{
			cbSize = Marshal.SizeOf<NOTIFYICONDATA>(),
			hWnd = _hwnd,
			uID = 1,
			uFlags = 7,
			uCallbackMessage = 1025,
			hIcon = _icon,
			szTip = tooltip,
			szInfo = "",
			szInfoTitle = ""
		};
		if (!Shell_NotifyIcon(0, ref _data))
		{
			int lastWin32Error2 = Marshal.GetLastWin32Error();
			throw new InvalidOperationException($"Shell_NotifyIcon 失败，Win32 错误 {lastWin32Error2}");
		}
	}

	public void SetTooltip(string text)
	{
		if (!_disposed)
		{
			_data.szTip = ((text.Length > 120) ? text.Substring(0, 120) : text);
			_data.uFlags = 4;
			Shell_NotifyIcon(1, ref _data);
		}
	}

	private nint WindowProc(nint hWnd, int msg, nint wParam, nint lParam)
	{
		if (msg == (int)TaskbarCreated && TaskbarCreated != IntPtr.Zero)
		{
			_data.uFlags = 7;
			Shell_NotifyIcon(0, ref _data);
			return IntPtr.Zero;
		}
		if (msg == 26 && lParam != IntPtr.Zero)
		{
			if (Marshal.PtrToStringUni(lParam) == "ImmersiveColorSet")
			{
				ReloadIconForTheme();
			}
			return IntPtr.Zero;
		}
		if (msg == 1025)
		{
			switch (((IntPtr)lParam).ToInt32())
			{
			case 515:
				this.ShowRequested?.Invoke();
				break;
			case 517:
				ShowMenu();
				break;
			}
			return IntPtr.Zero;
		}
		return DefWindowProc(hWnd, msg, wParam, lParam);
	}

	private void ReloadIconForTheme()
	{
		if (_disposed)
		{
			return;
		}
		string text = TrayIconPaths.ForCurrentTheme();
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		nint num = LoadImage(IntPtr.Zero, text, 1u, 16, 16, 16u);
		if (num != IntPtr.Zero)
		{
			nint icon = _icon;
			_icon = num;
			_data.hIcon = num;
			_data.uFlags = 2;
			Shell_NotifyIcon(1, ref _data);
			if (icon != IntPtr.Zero)
			{
				DestroyIcon(icon);
			}
		}
	}

	[DllImport("user32.dll")]
	private static extern bool DestroyIcon(nint icon);

	private void ShowMenu()
	{
		GetCursorPos(out var point);
		List<DeviceInfo> list = SafeDevices();
		nint menu = CreatePopupMenu();
		nint num = CreatePopupMenu();
		if (list.Count == 0)
		{
			AppendMenu(num, 1, IntPtr.Zero, "未发现设备");
			AppendMenu(num, 1, IntPtr.Zero, "① 手机打开「华为分享」");
			AppendMenu(num, 1, IntPtr.Zero, "② 与本机同一 Wi-Fi");
		}
		else
		{
			for (int i = 0; i < list.Count; i++)
			{
				DeviceInfo d = list[i];
				bool flag = SelectedTargets.Any((DeviceInfo x) => x.Address == d.Address);
				int flags = 0 | (flag ? 8 : 0);
				AppendMenu(num, flags, 1100 + i, d.Name);
			}
			AppendMenu(num, 2048, IntPtr.Zero, "");
			AppendMenu(num, 0, 1010, "重新扫描局域网");
			if (SelectedTargets.Count > 0)
			{
				AppendMenu(num, 0, 1011, "清除选择");
			}
		}
		AppendMenu(menu, 16, num, SelectedTargets.Count switch
		{
			0 => "发送目标：未选择", 
			1 => "发送目标：" + SelectedTargets[0].Name, 
			_ => $"发送目标：{SelectedTargets[0].Name} 等 {SelectedTargets.Count} 台", 
		});
		AppendMenu(menu, 2048, IntPtr.Zero, "");
		nint num2 = CreatePopupMenu();
		nint num3 = CreatePopupMenu();
		if (list.Count == 0)
		{
			AppendMenu(num2, 1, IntPtr.Zero, "未发现设备");
			AppendMenu(num3, 1, IntPtr.Zero, "未发现设备");
		}
		else
		{
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				AppendMenu(num2, 0, 1200 + num4, list[num4].Name);
				AppendMenu(num3, 0, 1300 + num4, list[num4].Name);
			}
		}
		AppendMenu(menu, 16, num2, "发送文件到手机");
		AppendMenu(menu, 16, num3, "发送剪贴板文本");
		if (SelectedTargets.Count > 1)
		{
			AppendMenu(menu, 0, 1400, $"发送给已选中的 {SelectedTargets.Count} 台…");
		}
		AppendMenu(menu, 2048, IntPtr.Zero, "");
		bool isRunning = ReceiverService.IsRunning;
		AppendMenu(menu, 0 | (isRunning ? 8 : 0), 1002, isRunning ? "正在接收（点击停止）" : "开始接收");
		AppendMenu(menu, 0, 1003, "打开收件目录");
		AppendMenu(menu, 0, 1005, "选择收件目录…");
		bool flag2 = SafeAutoAccept();
		AppendMenu(menu, 0 | (flag2 ? 8 : 0), 1006, "自动接收文件");
		bool isEnabled = AutostartService.IsEnabled;
		AppendMenu(menu, 0 | (isEnabled ? 8 : 0), 1007, "开机自启动");
		AppendMenu(menu, 2048, IntPtr.Zero, "");
		AppendMenu(menu, 0, 1001, "打开主窗口");
		AppendMenu(menu, 0, 1008, "打开传输日志");
		AppendMenu(menu, 0, 1009, "关于");
		AppendMenu(menu, 0, 1004, "退出");
		SetForegroundWindow(_hwnd);
		int num5 = TrackPopupMenu(menu, 290, point.X, point.Y, 0, _hwnd, IntPtr.Zero);
		DestroyMenu(menu);
		PostQuitMenu();
		if (num5 != 0)
		{
			HandleCommand(num5, list);
		}
	}

	private void HandleCommand(int cmd, List<DeviceInfo> devices)
	{
		switch (cmd)
		{
		case 1001:
			this.ShowRequested?.Invoke();
			return;
		case 1002:
			this.ReceiveToggled?.Invoke(!ReceiverService.IsRunning);
			return;
		case 1003:
			this.OpenDestRequested?.Invoke();
			return;
		case 1005:
			this.PickDestRequested?.Invoke();
			return;
		case 1006:
			this.AutoAcceptToggled?.Invoke(!SafeAutoAccept());
			return;
		case 1007:
			this.AutostartToggled?.Invoke(!AutostartService.IsEnabled);
			return;
		case 1008:
			this.HistoryFileRequested?.Invoke();
			return;
		case 1009:
			this.AboutRequested?.Invoke();
			return;
		case 1004:
			this.ExitRequested?.Invoke();
			return;
		case 1010:
			this.RescanRequested?.Invoke();
			return;
		case 1011:
			SelectedTargets.Clear();
			return;
		}
		if (cmd == 1400)
		{
			this.SendAllRequested?.Invoke(new List<DeviceInfo>(SelectedTargets));
			return;
		}
		if (cmd >= 1100 && cmd < 1100 + devices.Count)
		{
			DeviceInfo d = devices[cmd - 1100];
			DeviceInfo deviceInfo = SelectedTargets.FirstOrDefault((DeviceInfo x) => x.Address == d.Address);
			if (deviceInfo != null)
			{
				SelectedTargets.Remove(deviceInfo);
			}
			else
			{
				SelectedTargets.Add(d);
			}
			return;
		}
		int num = cmd - 1200;
		if (num >= 0 && num < devices.Count)
		{
			this.SendFilesRequested?.Invoke(devices[num]);
			return;
		}
		num = cmd - 1300;
		if (num >= 0 && num < devices.Count)
		{
			this.SendClipboardRequested?.Invoke(devices[num]);
		}
	}

	private static List<DeviceInfo> SafeDevices()
	{
		try
		{
			List<DeviceInfo> list = DeviceService.ReadLiveDevices();
			if (list.Count > 0)
			{
				return list;
			}
			return DeviceService.ReadFromLog();
		}
		catch
		{
			return new List<DeviceInfo>();
		}
	}

	private static bool SafeAutoAccept()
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

	private void PostQuitMenu()
	{
		SendMessage(_hwnd, 0, IntPtr.Zero, IntPtr.Zero);
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		try
		{
			Shell_NotifyIcon(2, ref _data);
			if (_hwnd != IntPtr.Zero)
			{
				DestroyWindow(_hwnd);
			}
		}
		catch
		{
		}
		GC.KeepAlive(_wndProc);
	}
}
