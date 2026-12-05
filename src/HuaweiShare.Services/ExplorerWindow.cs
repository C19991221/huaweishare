using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace HuaweiShare.Services;

/// <summary>
/// 负责"在资源管理器中打开收件目录"，并且不重复开窗：
/// 目录已经开着就把那个窗口拉到前面，没开才新开一个。
///
/// 实现上用 Shell.Application 的 COM 接口枚举所有资源管理器窗口
/// （不引用 System.Management，也不需要 WMI，进程里直接 late-binding）。
/// </summary>
public static class ExplorerWindow
{
	/// <summary>目录是否已经在某个资源管理器窗口里打开。</summary>
	public static bool IsOpen(string? folder)
	{
		return FindWindow(folder) != IntPtr.Zero;
	}

	/// <summary>
	/// 打开目录；如果已经开着，只把那个窗口激活，不再开第二个。
	/// 返回 true 表示执行了动作。
	/// </summary>
	public static bool OpenOrFocus(string? folder)
	{
		if (string.IsNullOrEmpty(folder))
		{
			return false;
		}
		try
		{
			string full = Path.GetFullPath(folder);
			IntPtr hwnd = FindWindow(full);
			if (hwnd != IntPtr.Zero)
			{
				BringToFront(hwnd);
				return true;
			}
			Directory.CreateDirectory(full);
			Process.Start(new ProcessStartInfo("explorer.exe", "\"" + full + "\"")
			{
				UseShellExecute = true
			});
			return true;
		}
		catch
		{
			return false;
		}
	}

	/// <summary>遍历 Shell.Application.Windows，找 LocationURL 指向该目录的窗口。</summary>
	private static IntPtr FindWindow(string? folder)
	{
		if (string.IsNullOrEmpty(folder))
		{
			return IntPtr.Zero;
		}
		string target;
		try
		{
			target = Path.GetFullPath(folder).TrimEnd('\\');
		}
		catch
		{
			return IntPtr.Zero;
		}
		object? shell = null;
		try
		{
			Type? type = Type.GetTypeFromProgID("Shell.Application");
			if (type == null)
			{
				return IntPtr.Zero;
			}
			shell = Activator.CreateInstance(type);
			if (shell == null)
			{
				return IntPtr.Zero;
			}
			// 注意：Shell.Application.Windows 是「方法」不是「属性」。
			// 用 GetProperty 调用会抛 DISP_E_MEMBERNOTFOUND(0x80020003)，
			// 被外层 catch 吞掉后一律返回 IntPtr.Zero —— 表现就是
			// 「已经开着的文件夹认不出来，每收一次文件就再弹一个新窗口」。
			object? windows = type.InvokeMember("Windows", BindingFlags.InvokeMethod, null, shell, null);
			if (windows == null)
			{
				return IntPtr.Zero;
			}
			Type windowsType = windows.GetType();
			int count = Convert.ToInt32(windowsType.InvokeMember("Count", BindingFlags.GetProperty, null, windows, null));
			for (int i = 0; i < count; i++)
			{
				object? item = null;
				try
				{
					item = windowsType.InvokeMember("Item", BindingFlags.InvokeMethod, null, windows, new object[]
					{
						i
					});
					if (item == null)
					{
						continue;
					}
					Type itemType = item.GetType();
					object? url = itemType.InvokeMember("LocationURL", BindingFlags.GetProperty, null, item, null);
					string? text = url as string;
					if (string.IsNullOrEmpty(text) || !text.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					string? local;
					try
					{
						local = new Uri(text).LocalPath.TrimEnd('\\');
					}
					catch
					{
						continue;
					}
					if (!string.Equals(local, target, StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
					object? handle = itemType.InvokeMember("HWND", BindingFlags.GetProperty, null, item, null);
					if (handle == null)
					{
						continue;
					}
					long value = Convert.ToInt64(handle);
					if (value != 0L)
					{
						return new IntPtr(value);
					}
				}
				catch
				{
				}
				finally
				{
					Release(item);
				}
			}
			return IntPtr.Zero;
		}
		catch
		{
			return IntPtr.Zero;
		}
		finally
		{
			Release(shell);
		}
	}

	private static void Release(object? com)
	{
		try
		{
			if (com != null && System.Runtime.InteropServices.Marshal.IsComObject(com))
			{
				System.Runtime.InteropServices.Marshal.ReleaseComObject(com);
			}
		}
		catch
		{
		}
	}

	private static void BringToFront(IntPtr hwnd)
	{
		try
		{
			Win32Window.ForceTopMost(hwnd);
			Win32Window.ShowAndFocus(hwnd);
			// 取消置顶，否则窗口会一直压在别的程序上面
			Win32Window.ClearTopMost(hwnd);
		}
		catch
		{
		}
	}
}
