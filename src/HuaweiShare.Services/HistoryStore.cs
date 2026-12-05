using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace HuaweiShare.Services;

/// <summary>
/// 记录每个接收文件的真实落盘路径。
/// 引擎写的 transfers.log 只有文件名和一行备注，没有"存到哪儿"，这里补上。
/// </summary>
public static class HistoryStore
{
	public sealed class Entry
	{
		public DateTime Time { get; set; }

		public string File { get; set; } = "";

		public string Path { get; set; } = "";

		public long Size { get; set; }
	}

	private const int MaxEntries = 800;

	private static readonly object Gate = new object();

	private static List<Entry>? _items;

	private static string FilePath
	{
		get
		{
			string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuaweiShare");
			try
			{
				Directory.CreateDirectory(dir);
			}
			catch
			{
			}
			return System.IO.Path.Combine(dir, "receive-paths.json");
		}
	}

	private static List<Entry> Items
	{
		get
		{
			lock (Gate)
			{
				if (_items != null)
				{
					return _items;
				}
				try
				{
					if (File.Exists(FilePath))
					{
						_items = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(FilePath)) ?? new List<Entry>();
					}
				}
				catch
				{
				}
				_items ??= new List<Entry>();
				return _items;
			}
		}
	}

	public static void Record(string path)
	{
		try
		{
			if (string.IsNullOrEmpty(path))
			{
				return;
			}
			long size = 0L;
			try
			{
				FileInfo info = new FileInfo(path);
				if (info.Exists)
				{
					size = info.Length;
				}
			}
			catch
			{
			}
			lock (Gate)
			{
				List<Entry> list = Items;
				list.Add(new Entry
				{
					Time = DateTime.Now,
					File = System.IO.Path.GetFileName(path),
					Path = path,
					Size = size
				});
				if (list.Count > MaxEntries)
				{
					list.RemoveRange(0, list.Count - MaxEntries);
				}
				Save();
			}
		}
		catch
		{
		}
	}

	private static void Save()
	{
		try
		{
			File.WriteAllText(FilePath, JsonSerializer.Serialize(_items, new JsonSerializerOptions
			{
				WriteIndented = false
			}));
		}
		catch
		{
		}
	}

	/// <summary>按文件名回溯最近一次的落盘路径（同名的取最新一条）。</summary>
	public static string? Lookup(string fileName)
	{
		try
		{
			if (string.IsNullOrEmpty(fileName))
			{
				return null;
			}
			lock (Gate)
			{
				Entry? hit = null;
				foreach (Entry e in Items)
				{
					if (string.Equals(e.File, fileName, StringComparison.OrdinalIgnoreCase))
					{
						hit = e;
					}
				}
				return hit?.Path;
			}
		}
		catch
		{
			return null;
		}
	}

	public static int Count
	{
		get
		{
			try
			{
				lock (Gate)
				{
					return Items.Count;
				}
			}
			catch
			{
				return 0;
			}
		}
	}

	// ———————————————— 剪贴板类分享 ————————————————
	// 手机把纯文本发过来时，引擎直接塞进剪贴板，落不下文件。
	// 这里把当时的内容留存一份，历史里才能显示"存了什么"。

	public sealed class Clip
	{
		public DateTime Time { get; set; }

		public int Chars { get; set; }

		public string Preview { get; set; } = "";

		public string Text { get; set; } = "";
	}

	private const int MaxClips = 200;

	private const int MaxClipChars = 8000;

	private static List<Clip>? _clips;

	private static string ClipPath
	{
		get
		{
			string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuaweiShare");
			try
			{
				Directory.CreateDirectory(dir);
			}
			catch
			{
			}
			return System.IO.Path.Combine(dir, "receive-clips.json");
		}
	}

	private static List<Clip> Clips
	{
		get
		{
			lock (Gate)
			{
				if (_clips != null)
				{
					return _clips;
				}
				try
				{
					if (File.Exists(ClipPath))
					{
						_clips = JsonSerializer.Deserialize<List<Clip>>(File.ReadAllText(ClipPath)) ?? new List<Clip>();
					}
				}
				catch
				{
				}
				_clips ??= new List<Clip>();
				return _clips;
			}
		}
	}

	public static void RecordClipboard(string text)
	{
		try
		{
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			string full = text.Length > MaxClipChars ? text.Substring(0, MaxClipChars) : text;
			string preview = text.Replace("\r", " ").Replace("\n", " ").Trim();
			if (preview.Length > 60)
			{
				preview = preview.Substring(0, 60) + "…";
			}
			lock (Gate)
			{
				List<Clip> list = Clips;
				// 同一个内容在 3 秒内重复上报就只留一条
				if (list.Count > 0)
				{
					Clip last = list[list.Count - 1];
					if (last.Text == full && (DateTime.Now - last.Time).TotalSeconds < 3.0)
					{
						return;
					}
				}
				list.Add(new Clip
				{
					Time = DateTime.Now,
					Chars = text.Length,
					Preview = preview,
					Text = full
				});
				if (list.Count > MaxClips)
				{
					list.RemoveRange(0, list.Count - MaxClips);
				}
				SaveClips();
			}
		}
		catch
		{
		}
	}

	private static void SaveClips()
	{
		try
		{
			File.WriteAllText(ClipPath, JsonSerializer.Serialize(_clips));
		}
		catch
		{
		}
	}

	/// <summary>按字数 + 记录时间找回当时那条剪贴板内容（引擎只给了字数）。</summary>
	public static Clip? LookupClipboard(int chars, DateTime? at = null)
	{
		try
		{
			lock (Gate)
			{
				Clip? hit = null;
				foreach (Clip c in Clips)
				{
					if (chars > 0 && c.Chars != chars)
					{
						continue;
					}
					// 有记录时间时，只认时间对得上的那条，避免把新内容套到旧记录上。
					if (at.HasValue && Math.Abs((c.Time - at.Value).TotalMinutes) > 5.0)
					{
						continue;
					}
					hit = c;
				}
				return hit;
			}
		}
		catch
		{
			return null;
		}
	}
}
