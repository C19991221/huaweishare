namespace HuaweiShare.Services;

public enum DeviceKind
{
	Phone,
	Tablet,
	Unknown,

	/// <summary>
	/// 别的电脑。协议里 type=12 的对端会被解析成 "computer"，
	/// 但我们自己的安卓 App 之前也谎报 12（见 discovery.rs 的 DEVICE_TYPE_PC），
	/// 所以这个值只在确实识别出是电脑时才用。
	/// </summary>
	Computer
}
