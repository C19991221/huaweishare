using System.Runtime.InteropServices;

namespace HuaweiShare;

internal static class Win32Window
{
	private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

	private const int DWMWA_BORDER_COLOR = 34;

	private const int DWMWA_CAPTION_COLOR = 35;

	private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;

	private const int DWMWCP_ROUND = 2;

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(nint hwnd, int attr, ref int value, int size);

	[DllImport("user32.dll")]
	private static extern uint GetDpiForWindow(nint hwnd);

	public static double ScaleFor(nint hwnd)
	{
		try
		{
			uint dpiForWindow = GetDpiForWindow(hwnd);
			return (dpiForWindow == 0) ? 1.0 : ((double)dpiForWindow / 96.0);
		}
		catch
		{
			return 1.0;
		}
	}

	/// <summary>
	/// DIP → 物理像素。AppWindow 全族收的是「screen coordinates」= 物理像素，
	/// DIP 只存在于 XAML 层，所以这里必须乘 DPI 比例。
	/// 注意用 Math.Round 而不是 (int) 强转：(int) 是向零截断，
	/// 差 1px 会让内容区比预期小一点、ScrollViewer 立刻冒出不该有的滚动条。
	/// </summary>
	public static int Px(nint hwnd, double dip)
	{
		return (int)System.Math.Round(dip * ScaleFor(hwnd));
	}

	/// <summary>
	/// true 表示主窗口用的是系统原生标题栏（带最小化 / 最大化 / 关闭三连、系统边框），
	/// 此时所有「自绘标题栏」的补丁都必须停用：
	/// WM_NCCALCSIZE 抠非客户区、裁掉顶边 1px、清系统边框色 —— 任何一个生效都会
	/// 把系统画的标题栏和边框抹掉，表现为又只剩一个关闭键或者干脆没有边框。
	/// </summary>
	public static bool UseNativeChrome { get; set; }

	public static void ApplyRoundedCorners(nint hwnd)
	{
		try
		{
			// DWMWCP_ROUND = 2（Win11）；Win10 19045 不认识 33 号属性，返回 E_INVALIDARG。
			// 在 Win10 上圆角只能靠 DwmSetWindowAttribute 之外的办法 —— 试过 SetWindowRgn，
			// 但那是 1-bit 掩模、没有抗锯齿，圆角会比 1px 边框还显眼，所以这里保持走 DWM：
			// Win11 上生效、Win10 上静默失败，窗口就是直角，跟系统原生窗口一致。
			int value = 2;
			DwmSetWindowAttribute(hwnd, 33, ref value, 4);
		}
		catch
		{
		}
	}

	public static void ApplyDarkFrame(nint hwnd)
	{
		try
		{
			int value = 1;
			DwmSetWindowAttribute(hwnd, 20, ref value, 4);
			int value2 = 0x1C1C1C;
			DwmSetWindowAttribute(hwnd, 35, ref value2, 4);
			int value3 = 0x2B2B2B;
			DwmSetWindowAttribute(hwnd, 34, ref value3, 4);
		}
		catch
		{
		}
	}

	public static void ClearSystemBorder(nint hwnd)
	{
		ClearSystemBorder(hwnd, dark: true);
	}

	public static void ClearSystemBorder(nint hwnd, bool dark)
	{
		try
		{
			if (UseNativeChrome)
			{
				// 原生标题栏下，边框和标题栏颜色交给 DWM 按系统主题画，
				// 我们只把「深色边框」这一条跟着主题设，别覆盖颜色本身。
				int darkFlag = dark ? 1 : 0;
				DwmSetWindowAttribute(hwnd, 20, ref darkFlag, 4);
				int round = 2;
				DwmSetWindowAttribute(hwnd, 33, ref round, 4);
				return;
			}
			// 不能用 -2(DWMWA_COLOR_NONE)：那是「不绘制」，实际会留在窗口最顶上
			// 一条 1px 的系统浅色线（浅色主题下 227,227,227，就是用户看到的白条）。
			// 直接把它设成和内容一样的底色，那条线就看不见了。
			int value = dark ? 0x202020 : 0xF3F3F3;
			DwmSetWindowAttribute(hwnd, 34, ref value, 4);
			int value2 = dark ? 0x202020 : 0xF3F3F3;
			DwmSetWindowAttribute(hwnd, 35, ref value2, 4);
			int value3 = (dark ? 1 : 0);
			DwmSetWindowAttribute(hwnd, 20, ref value3, 4);
			int value4 = 2;
			DwmSetWindowAttribute(hwnd, 33, ref value4, 4);
		}
		catch
		{
		}
	}

	private const int WM_GETMINMAXINFO = 36;

	private const int WM_NCCALCSIZE = 131;

	/// <summary>窗口被拖到另一块 DPI 不同的显示器时收到。</summary>
	private const int WM_DPICHANGED = 0x02E0;

	private static readonly System.Collections.Generic.List<nint> _ncHooked = new System.Collections.Generic.List<nint>();

	private static readonly SubclassProc _ncProc = NcSubclassProcImpl;

	private static nint NcSubclassProcImpl(nint hwnd, uint msg, nint wParam, nint lParam, nint id, nint data)
	{
		if (msg == WM_NCCALCSIZE && wParam != 0)
		{
			return 0;
		}
		// 跨屏拖拽：Windows 会给一个「保持 DIP 尺寸不变」的建议矩形，我们必须照它设。
		// 不处理的话窗口保持原来的物理像素尺寸，在 200% 屏上等于只剩一半大，
		// 界面里的 DIP 常量全都要重排，看起来就像「换台电脑就不对了」。
		if (msg == WM_DPICHANGED && lParam != 0)
		{
			try
			{
				RECT suggested = (RECT)Marshal.PtrToStructure(lParam, typeof(RECT));
				SetWindowPos(hwnd, 0, suggested.Left, suggested.Top,
					suggested.Right - suggested.Left, suggested.Bottom - suggested.Top, 0x14u);
			}
			catch
			{
			}
		}
		// WM_NCCALCSIZE 返回 0 之后，系统算最大化尺寸时仍按「带 8px 调整边框」的老账算，
		// 结果最大化的窗口会溢出屏幕四周各 8px、把任务栏盖住。这里把最大化尺寸
		// 直接钳到当前显示器的工作区。
		if (msg == WM_GETMINMAXINFO && lParam != 0)
		{
			try
			{
				nint monitor = MonitorFromWindow(hwnd, 2u);
				MONITORINFO info = default(MONITORINFO);
				info.cbSize = Marshal.SizeOf<MONITORINFO>();
				if (monitor != 0 && GetMonitorInfo(monitor, ref info))
				{
					MINMAXINFO mINMAXINFO = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));
					mINMAXINFO.MaxPosition.X = info.rcWork.Left;
					mINMAXINFO.MaxPosition.Y = info.rcWork.Top;
					mINMAXINFO.MaxTrackSize.X = info.rcWork.Right - info.rcWork.Left;
					mINMAXINFO.MaxTrackSize.Y = info.rcWork.Bottom - info.rcWork.Top;
					// MinTrackSize 是物理像素。写死 480 在 150% 屏上只允许缩到 320 DIP，
					// 那个宽度下两列卡片已经挤成一团了 —— 按当前窗口 DPI 换算成 480 DIP。
					double minScale = ScaleFor(hwnd);
					mINMAXINFO.MinTrackSize.X = (int)System.Math.Round(480.0 * minScale);
					mINMAXINFO.MinTrackSize.Y = (int)System.Math.Round(360.0 * minScale);
					Marshal.StructureToPtr(mINMAXINFO, lParam, fDeleteOld: false);
					return 0;
				}
			}
			catch
			{
			}
		}
		return DefSubclassProc(hwnd, msg, wParam, lParam);
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct MONITORINFO
	{
		public int cbSize;

		public RECT rcMonitor;

		public RECT rcWork;

		public uint dwFlags;
	}

	[DllImport("user32.dll")]
	private static extern nint MonitorFromWindow(nint hwnd, uint flags);

	[DllImport("user32.dll")]
	private static extern bool GetMonitorInfo(nint monitor, ref MONITORINFO info);

	public static void RemoveResizeBorder(nint hwnd)
	{
		try
		{
			if (UseNativeChrome)
			{
				return;
			}
			if (hwnd == 0 || _ncHooked.Contains(hwnd))
			{
				return;
			}
			nint functionPointerForDelegate = Marshal.GetFunctionPointerForDelegate(_ncProc);
			if (SetWindowSubclass(hwnd, functionPointerForDelegate, 0x48574E43, 0))
			{
				_ncHooked.Add(hwnd);
			}
			SetWindowPos(hwnd, 0, 0, 0, 0, 0, 0x27u);
		}
		catch
		{
		}
	}

	private const uint SWP_NOSIZE = 1u;

	private const uint SWP_NOMOVE = 2u;

	private const uint SWP_NOACTIVATE = 16u;

	private const uint SWP_SHOWWINDOW = 64u;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

	public static void ForceTopMost(nint hwnd)
	{
		try
		{
			if (hwnd != 0)
			{
				SetWindowPos(hwnd, -1, 0, 0, 0, 0, 0x13u);
			}
		}
		catch
		{
		}
	}

	public static void ForceTopMostVisible(nint hwnd)
	{
		try
		{
			if (hwnd != 0)
			{
				SetWindowPos(hwnd, -1, 0, 0, 0, 0, 0x53u);
			}
		}
		catch
		{
		}
	}

	/// <summary>把窗口恢复到普通 z 序（取消置顶）。</summary>
	public static void ClearTopMost(nint hwnd)
	{
		try
		{
			if (hwnd != 0)
			{
				SetWindowPos(hwnd, -2, 0, 0, 0, 0, 0x13u);
			}
		}
		catch
		{
		}
	}

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(nint hwnd, int cmd);

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(nint hwnd);

	public static void ShowAndFocus(nint hwnd)
	{
		try
		{
			if (hwnd == 0)
			{
				return;
			}
			ShowWindow(hwnd, 9);
			SetForegroundWindow(hwnd);
		}
		catch
		{
		}
	}

	private static readonly SubclassProc _proc = SubclassProcImpl;

	private static readonly System.Collections.Generic.List<nint> _hooked = new System.Collections.Generic.List<nint>();

	[UnmanagedFunctionPointer(CallingConvention.Winapi)]
	private delegate nint SubclassProc(nint hwnd, uint msg, nint wParam, nint lParam, nint id, nint data);

	[StructLayout(LayoutKind.Sequential)]
	private struct POINT
	{
		public int X;
		public int Y;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct MINMAXINFO
	{
		public POINT Reserved;

		public POINT MaxSize;

		public POINT MaxPosition;

		public POINT MinTrackSize;

		public POINT MaxTrackSize;
	}

	[DllImport("comctl32.dll", SetLastError = true)]
	private static extern bool SetWindowSubclass(nint hwnd, nint proc, nint id, nint data);

	[DllImport("comctl32.dll")]
	private static extern nint DefSubclassProc(nint hwnd, uint msg, nint wParam, nint lParam);

	private static nint SubclassProcImpl(nint hwnd, uint msg, nint wParam, nint lParam, nint id, nint data)
	{
		if (msg == WM_GETMINMAXINFO)
		{
			try
			{
				MINMAXINFO mINMAXINFO = (MINMAXINFO)Marshal.PtrToStructure(lParam, typeof(MINMAXINFO));
				mINMAXINFO.MinTrackSize.X = 1;
				mINMAXINFO.MinTrackSize.Y = 1;
				Marshal.StructureToPtr(mINMAXINFO, lParam, fDeleteOld: false);
			}
			catch
			{
			}
		}
		return DefSubclassProc(hwnd, msg, wParam, lParam);
	}

	private const int GWL_STYLE = -16;

	private const int GWL_EXSTYLE = -20;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern int GetWindowLongW(nint hWnd, int index);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern int SetWindowLongW(nint hWnd, int index, int value);

	public static void MakeBorderless(nint hwnd)
	{
		try
		{
			if (hwnd == 0)
			{
				return;
			}
			const int WS_CAPTION = 0x00C00000;
			const int WS_THICKFRAME = 0x00040000;
			const int WS_MINIMIZEBOX = 0x00020000;
			const int WS_MAXIMIZEBOX = 0x00010000;
			const int WS_SYSMENU = 0x00080000;
			const int WS_EX_CLIENTEDGE = 0x00000200;
			const int WS_EX_WINDOWEDGE = 0x00000100;
			const int WS_EX_STATICEDGE = 0x00020000;
			const int WS_EX_DLGMODALFRAME = 0x00000001;
			int style = GetWindowLongW(hwnd, -16);
			style &= ~WS_CAPTION;
			style &= ~WS_THICKFRAME;
			style &= ~WS_MINIMIZEBOX;
			style &= ~WS_MAXIMIZEBOX;
			style &= ~WS_SYSMENU;
			SetWindowLongW(hwnd, -16, style);
			int ex = GetWindowLongW(hwnd, -20);
			ex &= ~WS_EX_CLIENTEDGE;
			ex &= ~WS_EX_WINDOWEDGE;
			ex &= ~WS_EX_STATICEDGE;
			ex &= ~WS_EX_DLGMODALFRAME;
			SetWindowLongW(hwnd, -20, ex);
			SetWindowPos(hwnd, 0, 0, 0, 0, 0, 0x27u);
			SetWindowPos(hwnd, 0, 0, 0, 0, 0, 0x23u);
		}
		catch
		{
		}
	}

	[DllImport("gdi32.dll")]
	private static extern nint CreateRoundRectRgn(int left, int top, int right, int bottom, int widthEllipse, int heightEllipse);

	[DllImport("user32.dll")]
	private static extern int SetWindowRgn(nint hWnd, nint hRgn, bool redraw);

	[DllImport("user32.dll")]
	private static extern bool GetClientRect(nint hWnd, out RECT lpRect);

	[StructLayout(LayoutKind.Sequential)]
	private struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	public static void ApplyRoundRegion(nint hwnd, int radius)
	{
		try
		{
			if (hwnd == 0 || radius <= 0)
			{
				return;
			}
			RECT rect;
			if (!GetClientRect(hwnd, out rect))
			{
				return;
			}
			int num = rect.Right - rect.Left;
			int num2 = rect.Bottom - rect.Top;
			if (num <= 0 || num2 <= 0)
			{
				return;
			}
			nint hRgn = CreateRoundRectRgn(0, 0, num + 1, num2 + 1, radius * 2, radius * 2);
			if (hRgn != 0)
			{
				SetWindowRgn(hwnd, hRgn, true);
			}
		}
		catch
		{
		}
	}

	public static void AllowTinyWindow(nint hwnd)
	{
		try
		{
			if (hwnd == 0 || _hooked.Contains(hwnd))
			{
				return;
			}
			nint proc = Marshal.GetFunctionPointerForDelegate(_proc);
			if (SetWindowSubclass(hwnd, proc, 0x48575331, 0))
			{
				_hooked.Add(hwnd);
			}
		}
		catch
		{
		}
	}

	private const uint WM_WINDOWPOSCHANGING = 70u;

	private const uint SWP_NOZORDER_FLAG = 4u;

	private static readonly nint HWND_TOPMOST = -1;

	private static readonly SubclassProc _topProc = TopMostProcImpl;

	private static readonly System.Collections.Generic.List<nint> _pinned = new System.Collections.Generic.List<nint>();

	[StructLayout(LayoutKind.Sequential)]
	private struct WINDOWPOS
	{
		public nint hwnd;

		public nint hwndInsertAfter;

		public int x;

		public int y;

		public int cx;

		public int cy;

		public uint flags;
	}

	private static nint TopMostProcImpl(nint hwnd, uint msg, nint wParam, nint lParam, nint id, nint data)
	{
		if (msg == 70)
		{
			try
			{
				WINDOWPOS wINDOWPOS = (WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(WINDOWPOS));
				if ((wINDOWPOS.flags & 4u) == 0)
				{
					wINDOWPOS.hwndInsertAfter = -1;
					Marshal.StructureToPtr(wINDOWPOS, lParam, fDeleteOld: false);
				}
			}
			catch
			{
			}
		}
		return DefSubclassProc(hwnd, msg, wParam, lParam);
	}

	[DllImport("user32.dll")]
	private static extern bool IsZoomed(nint hwnd);

	/// <summary>窗口是不是最大化状态。</summary>
	public static bool IsMaximized(nint hwnd)
	{
		try
		{
			return hwnd != 0 && IsZoomed(hwnd);
		}
		catch
		{
			return false;
		}
	}
	public static void PinTopMost(nint hwnd)
	{
		try
		{
			if (hwnd == 0 || _pinned.Contains(hwnd))
			{
				return;
			}
			nint proc = Marshal.GetFunctionPointerForDelegate(_topProc);
			if (SetWindowSubclass(hwnd, proc, 0x48575432, 0))
			{
				_pinned.Add(hwnd);
			}
			SetWindowPos(hwnd, -1, 0, 0, 0, 0, 0x13u);
		}
		catch
		{
		}
	}

	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(nint hwnd, out RECT rect);

	[DllImport("gdi32.dll")]
	private static extern nint CreateRectRgn(int left, int top, int right, int bottom);

	private static readonly System.Collections.Generic.List<nint> _trimmed = new System.Collections.Generic.List<nint>();

	private static readonly System.Collections.Generic.Dictionary<nint, int> _shifted = new System.Collections.Generic.Dictionary<nint, int>();

	/// <summary>
	/// 去掉窗口最顶上那 1 DIP 系统边框。
	///
	/// 为什么还要 region：Win10 19045 上 DWMWA_BORDER_COLOR(34) / DWMWA_CAPTION_COLOR(35)
	/// 直接返回 E_INVALIDARG（Win11 22000+ 才支持），所以 ClearSystemBorder 设的底色
	/// 在 Win10 上根本没生效，窗口最顶那条 #FFFFFF 的线会一直在。
	/// 实测：不裁的话顶行就是纯白，衬在 #F3F3F3 页面上非常明显。
	///
	/// 原来的实现按「1 物理像素 = 1 DIP」算，在 125%/150% 下裁掉的是 0.67~0.8 DIP，
	/// 内容顶部会被削掉一点点；更麻烦的是补偿位移写死 ±1，最大化/还原来回切几次，
	/// 窗口就一路往上爬。现在改成按 DPI 算出「1 DIP 等于几个物理像素」，
	/// 裁剪和位移用同一个值，还原时原样还回去，不会累积漂移。
	/// </summary>
	public static void TrimTopLine(nint hwnd)
	{
		try
		{
			if (UseNativeChrome)
			{
				return;
			}
			if (hwnd == 0 || _trimmed.Contains(hwnd))
			{
				return;
			}
			if (!GetWindowRect(hwnd, out RECT rect))
			{
				return;
			}
			int width = rect.Right - rect.Left;
			int height = rect.Bottom - rect.Top;
			if (width <= 4 || height <= 4)
			{
				return;
			}
			// DWM 那条系统边框恒为 1 物理像素，不随 DPI 放大，所以固定裁 1 像素。
			// 裁掉之后内容顶到窗口最上沿，但底边会少 1px，所以先把窗口整体上移 1px 再裁，
			// 这样外框位置不变、内容也不缺。位移只做一次并记账（_shifted），
			// 因为 260ms 定时器会反复进来，每次都挪的话窗口会一路往上爬。
			int cut = 1;
			if (cut >= height)
			{
				return;
			}
			if (!_shifted.ContainsKey(hwnd))
			{
				SetWindowPos(hwnd, 0, rect.Left, rect.Top - cut, 0, 0, 0x15u);
				_shifted[hwnd] = cut;
			}
			nint rgn = CreateRectRgn(0, cut, width, height);
			if (rgn != 0 && SetWindowRgn(hwnd, rgn, true) != 0)
			{
				_trimmed.Add(hwnd);
			}
		}
		catch
		{
		}
	}

	/// <summary>窗口尺寸变了要重算 region（悬浮窗可缩放时才需要）。</summary>
	public static void RetrimTopLine(nint hwnd)
	{
		try
		{
			_trimmed.Remove(hwnd);
		}
		catch
		{
		}
		TrimTopLine(hwnd);
	}

	/// <summary>最大化 / 还原时清理旧的 region。
	/// TrimTopLine 已经不再设 region（改用 DWM 边框色），这里只需把历史状态清掉。</summary>
	public static void UnsetTrim(nint hwnd)
	{
		try
		{
			if (hwnd == 0)
			{
				return;
			}
			SetWindowRgn(hwnd, 0, true);
			_trimmed.Remove(hwnd);
			// 把当初为了补裁切而向上挪的位移原样还回去，否则反复最大化/还原会一路上漂。
			if (_shifted.TryGetValue(hwnd, out int cut) && !IsMaximized(hwnd) && GetWindowRect(hwnd, out RECT rect))
			{
				SetWindowPos(hwnd, 0, rect.Left, rect.Top + cut, 0, 0, 0x15u);
			}
			_shifted.Remove(hwnd);
		}
		catch
		{
		}
	}
}




