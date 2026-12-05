using System;
using System.Runtime.InteropServices;
using System.Text;

namespace HuaweiShare.Services;

public static class EngineApi
{
	public delegate int ConfirmCallback(nint peer, uint files, uint folders, ulong bytes, uint timeoutMs);

	public delegate void EventCallback(int kind, nint title, nint body);

	private const string Dll = "hsharengine";

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern nint hse_version();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern void hse_free_string(nint ptr);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern nint hse_last_error();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_scan(uint seconds, nint outDevices, nuint capacity, out nuint written);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern void hse_set_confirm_handler(ConfirmCallback? cb);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern void hse_set_event_handler(EventCallback? cb);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_live_devices(nint outDevices, nuint capacity, out nuint written);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern void hse_free_devices(nint items, nuint count);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_send(nint ip, ushort port, nint files, nuint count, nint deviceName, ProgressCallback? callback, nint userData);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern void hse_cancel();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern nint hse_local_address();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_probe(nint ip, ushort port, uint timeoutMs);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern nint hse_default_dest();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern nint hse_current_dest();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_set_dest(nint path);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_auto_accept();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_set_auto_accept(int on);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern nint hse_history_path();

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern int hse_start_service(nint dest, nint name, ushort port, int autoAccept);

	[DllImport("hsharengine", CallingConvention = CallingConvention.Cdecl)]
	public static extern void hse_stop_service();

	public static nint ToUtf8(string text)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		nint num = Marshal.AllocHGlobal(bytes.Length + 1);
		Marshal.Copy(bytes, 0, num, bytes.Length);
		Marshal.WriteByte(num, bytes.Length, 0);
		return num;
	}

	public static void Free(nint ptr)
	{
		if (ptr != IntPtr.Zero)
		{
			Marshal.FreeHGlobal(ptr);
		}
	}

	public static string? ReadString(nint ptr)
	{
		if (ptr == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			return Marshal.PtrToStringUTF8(ptr);
		}
		finally
		{
			hse_free_string(ptr);
		}
	}

	/// <summary>
	/// 取引擎版本号。
	///
	/// 注意：<c>hse_version()</c> 返回的是 DLL 里的**静态字符串常量**，
	/// 和其它几个返回新分配内存的接口（hse_local_address / hse_current_dest /
	/// hse_default_dest / hse_history_path）不一样，**绝对不能**交给
	/// <c>hse_free_string</c> 释放 —— 一释放就是 AccessViolation，
	/// 整个进程直接 0xC0000005 退出，连异常都接不住。
	///
	/// 所以这里单独走「只读不还」的路子。
	/// </summary>
	public static string Version()
	{
		try
		{
			nint ptr = hse_version();
			return ptr == IntPtr.Zero ? "" : (Marshal.PtrToStringUTF8(ptr) ?? "");
		}
		catch
		{
			return "";
		}
	}

	public static string LastError()
	{
		nint num = hse_last_error();
		object obj;
		if (num != IntPtr.Zero)
		{
			obj = Marshal.PtrToStringUTF8(num);
			if (obj == null)
			{
				return "";
			}
		}
		else
		{
			obj = "";
		}
		return (string)obj;
	}
}
