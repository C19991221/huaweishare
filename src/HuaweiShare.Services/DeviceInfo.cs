using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace HuaweiShare.Services;

public sealed class DeviceInfo : INotifyPropertyChanged
{
	private bool _isOnline;

	private bool _isFavorite;

	public string Name { get; set; } = "";

	public string Id { get; set; } = "";

	public string Ip { get; set; } = "";

	public int Port { get; set; }

	public DeviceKind Kind { get; set; } = DeviceKind.Unknown;

	public bool Accepts { get; set; } = true;

	public bool IsOnline
	{
		get
		{
			return _isOnline;
		}
		set
		{
			Set(ref _isOnline, value, "IsOnline");
		}
	}

	public bool IsFavorite
	{
		get
		{
			return _isFavorite;
		}
		set
		{
			Set(ref _isFavorite, value, "IsFavorite");
		}
	}

	public string Address => $"{Ip}:{Port}";

	public string KindText => Kind switch
	{
		DeviceKind.Phone => "手机", 
		DeviceKind.Tablet => "平板", 
		DeviceKind.Computer => "电脑", 
		_ => "设备", 
	};

	public string Glyph
	{
		get
		{
			switch (Kind)
			{
			case DeviceKind.Tablet:
				return "\ue70a";
			case DeviceKind.Computer:
				return "\ue7f4";
			default:
				return "\ue8ea";
			}
		}
	}

	public string Subtitle => KindText + "    " + Ip;

	public event PropertyChangedEventHandler? PropertyChanged;

	private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
	{
		if (!object.Equals(field, value))
		{
			field = value;
			this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
		}
	}
}
