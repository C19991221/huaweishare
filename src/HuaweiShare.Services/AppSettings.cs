using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HuaweiShare.Services;

public sealed class AppSettings
{
	public string DeviceName { get; set; } = "";

	public bool FloatingVisible { get; set; }

	public int FloatingX { get; set; } = int.MinValue;

	public int FloatingY { get; set; } = int.MinValue;

	public string ReceiveDir { get; set; } = "";

	public bool OpenFolderAfterReceive { get; set; }

	public bool AutoAccept { get; set; }

	public string HotspotSsid { get; set; } = "";

	public string HotspotPassphrase { get; set; } = "";

	public bool HotspotAutoStart { get; set; }

	/// <summary>
	/// 手机发来的纯文本（引擎会直接塞进剪贴板、不落文件）是否同时存一份 .txt 到收件目录。
	/// 默认开：用户要的是「能看见文件」，剪贴板照旧也写。
	/// </summary>
	public bool ClipboardToFile { get; set; } = true;

	/// <summary>「首次连接要先在手机端设成所有人可见」这条提示是否已经展示过。</summary>
	public bool VisibilityTipShown { get; set; }

	/// <summary>热点名称，空则按设备名自动生成。</summary>
	[JsonIgnore]
	public string EffectiveHotspotSsid => string.IsNullOrWhiteSpace(HotspotSsid) ? (EffectiveDeviceName + "-Share") : HotspotSsid.Trim();

	/// <summary>热点密码，空则用固定的可读默认值。</summary>
	[JsonIgnore]
	public string EffectiveHotspotPassphrase
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(HotspotPassphrase) && HotspotPassphrase.Trim().Length >= 8)
			{
				return HotspotPassphrase.Trim();
			}
			string text = Environment.MachineName.Replace("-", "");
			if (text.Length > 6)
			{
				text = text.Substring(text.Length - 6);
			}
			return "hshare" + text;
		}
	}

	private static readonly object Gate = new object();

	private static AppSettings? _current;

	public static AppSettings Current
	{
		get
		{
			lock (Gate)
			{
				if (_current == null)
				{
					_current = Load();
				}
				return _current;
			}
		}
	}

	[JsonIgnore]
	public static string Dir
	{
		get
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HuaweiShare");
			try
			{
				Directory.CreateDirectory(text);
			}
			catch
			{
			}
			return text;
		}
	}

	private static string FilePath => Path.Combine(Dir, "app-settings.json");

	[JsonIgnore]
	public string EffectiveDeviceName
	{
		get
		{
			if (string.IsNullOrWhiteSpace(DeviceName))
			{
				return Environment.MachineName;
			}
			return DeviceName.Trim();
		}
	}

	[JsonIgnore]
	public string EffectiveReceiveDir
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(ReceiveDir))
			{
				return ReceiveDir.Trim();
			}
			string text = DefaultReceiveDir();
			return Path.Combine(text, "Huawei Share");
		}
	}

	public static string DefaultReceiveDir()
	{
		try
		{
			string text = Windows.Storage.UserDataPaths.GetDefault().Downloads;
			if (!string.IsNullOrWhiteSpace(text))
			{
				return text;
			}
		}
		catch
		{
		}
		try
		{
			string text2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
			if (!string.IsNullOrWhiteSpace(text2))
			{
				return text2;
			}
		}
		catch
		{
		}
		return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
	}

	// 以前这里有个 BoundDevice 属性 + Bind() 方法，把一台手机的 IP 和端口记在
	// app-settings.json 里，主页面、悬浮窗、右键菜单都往它发。问题在于端口是引擎
	// 随机分配的，手机关一次「华为分享」再开就换了端口，而绑定记的还是旧端口，
	// 于是所有发送都打到死端口上——用户看到的就是「点了没反应、发不出去」。
	// 现在改成每次都现场选设备，不再持久化任何设备目标。

	private static AppSettings Load()
	{
		try
		{
			if (File.Exists(FilePath))
			{
				AppSettings? appSettings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath));
				if (appSettings != null)
				{
					return appSettings;
				}
			}
		}
		catch
		{
		}
		return new AppSettings();
	}

	public void Save()
	{
		lock (Gate)
		{
			try
			{
				JsonSerializerOptions jsonSerializerOptions = new JsonSerializerOptions
				{
					WriteIndented = true
				};
				File.WriteAllText(FilePath, JsonSerializer.Serialize(this, jsonSerializerOptions));
			}
			catch
			{
			}
		}
	}
}

