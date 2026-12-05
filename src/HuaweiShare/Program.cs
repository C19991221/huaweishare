using System;
using System.Linq;
using System.Threading;
using HuaweiShare.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinRT;

namespace HuaweiShare;

public static class Program
{
	private const string MutexName = "Local\\HuaweiShare.SingleInstance.v1";

	/// <summary>开机自启用的开关：只进托盘，不弹主窗口。</summary>
	public const string TrayArgument = "--tray";

	/// <summary>改完设备名后重启自己用的开关：等上一个进程退出后再接管。</summary>
	public const string RestartArgument = "--rename-restart";

	/// <summary>
	/// 右键菜单里点了具体设备时带上的开关，后面紧跟 <c>地址:端口</c>。
	/// 有它就直接发给这台设备，不再弹选择框。
	/// </summary>
	public const string TargetArgument = "--to";

	[STAThread]
	private static void Main(string[] args)
	{
		bool tray = Has(args, TrayArgument);
		bool restart = Has(args, RestartArgument);
		// 改名重启时旧进程还在退出中，多等一会儿再抢单实例锁；
		// 正常启动不等，抢不到就直接把命令转给已有实例。
		Mutex? mutex = AcquireMutex(restart ? TimeSpan.FromSeconds(20.0) : TimeSpan.Zero, out bool createdNew);
		try
		{
			if (!createdNew || mutex == null)
			{
				Forward(args, tray);
				return;
			}
			ComWrappersSupport.InitializeComWrappers();
			Application.Start(delegate
			{
				SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
				new App(args);
			});
		}
		finally
		{
			if (mutex != null)
			{
				try
				{
					mutex.ReleaseMutex();
				}
				catch
				{
				}
				mutex.Dispose();
			}
		}
	}

	private static bool Has(string[] args, string flag)
	{
		return args.Any((string a) => a.Equals(flag, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>抢单实例锁；<paramref name="wait"/> 为等待时长，超时返回 null。</summary>
	private static Mutex? AcquireMutex(TimeSpan wait, out bool createdNew)
	{
		DateTime deadline = DateTime.UtcNow + wait;
		while (true)
		{
			bool mine;
			Mutex mutex = new Mutex(initiallyOwned: true, MutexName, out mine);
			if (mine)
			{
				createdNew = true;
				return mutex;
			}
			mutex.Dispose();
			if (DateTime.UtcNow >= deadline)
			{
				createdNew = false;
				return null;
			}
			Thread.Sleep(200);
		}
	}

	/// <summary>已经有实例在跑：把这次启动的意图转给那个实例。</summary>
	private static void Forward(string[] args, bool tray)
	{
		try
		{
			if (Has(args, "--float"))
			{
				IpcClient.SendCommand("float");
				return;
			}
			// 右键菜单点了具体设备：带上目标地址转发，别让对面再弹一次选择框。
			string target = Ipc.ExtractTarget(args);
			// 用 FileArguments 而不是 NormalizeFiles：
			// 后者会因为文件暂时取不到而返回空，然后走到下面的「弹主窗口」分支，
			// 用户看到的就是「右键某个文件却打开了主页面」。
			if (Ipc.FileArguments(args).Length != 0)
			{
				IpcClient.SendFiles(args, target);
				return;
			}
			if (tray)
			{
				// 开机自启时已经有实例在跑，什么都不用做——别把主窗口叫出来。
				return;
			}
			IpcClient.SendCommand("show");
		}
		catch
		{
		}
	}
}
