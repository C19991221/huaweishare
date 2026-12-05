using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using HuaweiShare.Services;
using Microsoft.UI.Dispatching;

namespace HuaweiShare;

public static class EngineCallbacks
{
	private static DispatcherQueue? _ui;

	private static bool _registered;

	private static EngineApi.ConfirmCallback? _confirmKeep;

	private static EngineApi.EventCallback? _eventKeep;

	private static readonly object PendingGate = new object();

	private static PendingConfirm? _pending;

	public static void Register(DispatcherQueue ui)
	{
		_ui = ui;
		if (!_registered)
		{
			_confirmKeep = OnConfirm;
			_eventKeep = OnEvent;
			EngineApi.hse_set_confirm_handler(_confirmKeep);
			EngineApi.hse_set_event_handler(_eventKeep);
			_registered = true;
		}
	}

	private static int OnConfirm(nint peer, uint files, uint folders, ulong bytes, uint timeoutMs)
	{
		DispatcherQueue? ui = _ui;
		if (ui == null)
		{
			return 0;
		}
		try
		{
			if (EngineApi.hse_auto_accept() != 0)
			{
				return 1;
			}
		}
		catch
		{
		}
		string peerName = Marshal.PtrToStringUTF8(peer) ?? "未知设备";
		int timeoutSeconds = ClampTimeout(timeoutMs);
		PendingConfirm request = new PendingConfirm(peerName, (int)files, (int)folders, bytes, timeoutSeconds);
		if (!ui.TryEnqueue(request.Show))
		{
			MainWindow.Log("确认框无法投递到 UI 线程，按拒绝处理");
			return 0;
		}
		int waitMs = Math.Max(1000, timeoutSeconds * 1000 - 400);
		bool accepted = request.WaitForAnswer(waitMs);
		request.Close();
		MainWindow.Log("确认框结果: " + (accepted ? "接受" : "拒绝或超时"));
		return accepted ? 1 : 0;
	}

	private static int ClampTimeout(uint timeoutMs)
	{
		if (timeoutMs == 0)
		{
			return 30;
		}
		int seconds = (int)(timeoutMs / 1000);
		return Math.Clamp(seconds, 5, 300);
	}

	private static void OnEvent(int kind, nint title, nint body)
	{
		DispatcherQueue? ui = _ui;
		if (ui == null)
		{
			return;
		}
		string t = Marshal.PtrToStringUTF8(title) ?? "";
		string b = Marshal.PtrToStringUTF8(body) ?? "";
		// 引擎的"接收完成"只代表它自己认为收完了（内部有"按成功处理"的兜底），
		// 实际落盘可能不完整。这里屏蔽它的成功提示，改由 ReceiveWatcher 按真实文件出现来提示。
		if (t.Contains("接收完成") || b.Contains("接收完成"))
		{
			MainWindow.Log("引擎接收完成事件（已屏蔽成功提示）: " + t + " / " + b);
			return;
		}
		ui.TryEnqueue(delegate
		{
			try
			{
				ToastWindow.Push(t, b, kind == 1);
			}
			catch (Exception ex)
			{
				MainWindow.Log("气泡异常: " + ex);
			}
		});
	}

	private sealed class PendingConfirm
	{
		private readonly TaskCompletionSource<bool> _answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

		private readonly string _peer;

		private readonly int _files;

		private readonly int _folders;

		private readonly ulong _bytes;

		private readonly int _timeoutSeconds;

		private ConfirmWindow? _window;

		private int _closed;

		public PendingConfirm(string peer, int files, int folders, ulong bytes, int timeoutSeconds)
		{
			_peer = peer;
			_files = files;
			_folders = folders;
			_bytes = bytes;
			_timeoutSeconds = timeoutSeconds;
		}

		public void Show()
		{
			try
			{
				PendingConfirm? previous;
				lock (PendingGate)
				{
					previous = _pending;
					_pending = this;
				}
				if (previous != null)
				{
					previous.Close();
				}
				ConfirmWindow window = new ConfirmWindow(_peer, _files, _folders, _bytes, _timeoutSeconds);
				_window = window;
				window.ShowCard();
				_ = window.Result.ContinueWith(delegate(Task<bool> task)
				{
					_answer.TrySetResult(task.Status == TaskStatus.RanToCompletion && task.Result);
				}, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
			}
			catch (Exception ex)
			{
				MainWindow.Log("确认框异常: " + ex);
				_answer.TrySetResult(result: false);
			}
		}

		public bool WaitForAnswer(int milliseconds)
		{
			try
			{
				if (_answer.Task.Wait(milliseconds))
				{
					return _answer.Task.Result;
				}
			}
			catch
			{
			}
			return false;
		}

		public void Close()
		{
			if (Interlocked.Exchange(ref _closed, 1) != 0)
			{
				return;
			}
			_answer.TrySetResult(result: false);
			try
			{
				_window?.ForceClose();
			}
			catch
			{
			}
		}
	}
}
