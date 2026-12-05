using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.UI.Dispatching;

namespace HuaweiShare.Services;

/// <summary>
/// 监视收件目录。引擎没有暴露接收进度回调，只能靠目录快照推断：
/// 每个文件的大小变化即视为进度，全部稳定 1.2 秒即视为接收完成。
/// </summary>
public sealed class ReceiveWatcher
{
	private sealed class Entry
	{
		public long Size;

		public DateTime LastWrite;

		public string Path = "";
	}

	private static readonly ReceiveWatcher _instance = new ReceiveWatcher();

	private readonly Dictionary<string, Entry> _known = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

	private DispatcherQueueTimer? _timer;

	private string _dir = "";

	private bool _primed;

	private DateTime _lastChange = DateTime.MinValue;

	private bool _busy;

	/// <summary>本轮正在接收的文件（新出现的或有大小变化的），完成时逐个回调。</summary>
	private readonly HashSet<string> _pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public static ReceiveWatcher Instance => _instance;

	public event Action<string>? FileCompleted;

	public event Action<string>? Completed;

	public event Action<long, string>? Progress;

	public long PeakBytes { get; private set; }

	public bool IsReceiving => _busy;

	public string CurrentFile { get; private set; } = "";

	public long CurrentBytes { get; private set; }

	public string WatchDir => _dir;

	public void Attach(DispatcherQueue queue)
	{
		if (_timer != null)
		{
			return;
		}
		_dir = AppSettings.Current.EffectiveReceiveDir;
		_timer = queue.CreateTimer();
		_timer.Interval = TimeSpan.FromMilliseconds(300);
		_timer.Tick += delegate
		{
			Tick();
		};
		_timer.Start();
	}

	public void Rewatch()
	{
		_dir = AppSettings.Current.EffectiveReceiveDir;
		lock (_known)
		{
			_known.Clear();
		}
		_primed = false;
	}

	private void Tick()
	{
		try
		{
			if (string.IsNullOrEmpty(_dir))
			{
				_dir = AppSettings.Current.EffectiveReceiveDir;
			}
			if (!Directory.Exists(_dir))
			{
				return;
			}
			Dictionary<string, Entry> dictionary = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in Directory.EnumerateFiles(_dir))
			{
				try
				{
					FileInfo fileInfo = new FileInfo(item);
					dictionary[item] = new Entry
					{
						Path = item,
						Size = fileInfo.Length,
						LastWrite = fileInfo.LastWriteTimeUtc
					};
				}
				catch
				{
				}
			}
			if (!_primed)
			{
				lock (_known)
				{
					_known.Clear();
					foreach (KeyValuePair<string, Entry> item2 in dictionary)
					{
						_known[item2.Key] = item2.Value;
					}
				}
				_primed = true;
				return;
			}
			List<string> list = new List<string>();
			long num = 0L;
			bool flag = false;
			lock (_known)
			{
				foreach (KeyValuePair<string, Entry> item3 in dictionary)
				{
					if (!_known.TryGetValue(item3.Key, out Entry? value))
					{
						if (item3.Value.Size > 0)
						{
							_known[item3.Key] = item3.Value;
							flag = true;
							num = Math.Max(num, item3.Value.Size);
							CurrentFile = Path.GetFileName(item3.Key);
							list.Add(item3.Key);
							_pending.Add(item3.Key);
						}
						continue;
					}
					if (item3.Value.Size != value.Size)
					{
						_known[item3.Key] = item3.Value;
						flag = true;
						num = Math.Max(num, item3.Value.Size);
						CurrentFile = Path.GetFileName(item3.Key);
						_pending.Add(item3.Key);
					}
				}
				foreach (string item4 in _known.Keys.ToList())
				{
					if (!dictionary.ContainsKey(item4))
					{
						_known.Remove(item4);
					}
				}
			}
			if (flag)
			{
				_busy = true;
				_lastChange = DateTime.UtcNow;
				CurrentBytes = num;
				PeakBytes = Math.Max(PeakBytes, num);
				Progress?.Invoke(num, CurrentFile);
				return;
			}
			if (_busy && (DateTime.UtcNow - _lastChange).TotalMilliseconds > 1200)
			{
				_busy = false;
				CurrentBytes = 0L;
				CurrentFile = "";
				PeakBytes = 0L;
				// 用 _pending 而不是 list：list 只在本轮最后一次"有变化"的 tick 里被填充，
				// 多文件连续到达时会把前面几个丢掉。
				List<string> done = _pending.ToList();
				_pending.Clear();
				foreach (string item5 in done)
				{
					HistoryStore.Record(item5);
					FileCompleted?.Invoke(item5);
				}
				Completed?.Invoke(_dir);
				return;
			}
		}
		catch
		{
		}
	}
}
