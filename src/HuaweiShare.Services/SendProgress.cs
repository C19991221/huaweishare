using System;

namespace HuaweiShare.Services;

public sealed record SendProgress(TransferPhase Phase, ulong Written, ulong Total, uint SpeedKbps, string Message)
{
	public double Percent
	{
		get
		{
			if (Total != 0L)
			{
				return Math.Min(100.0, (double)Written * 100.0 / (double)Total);
			}
			return 0.0;
		}
	}

	public string SizeText
	{
		get
		{
			if (Total != 0L)
			{
				return HumanSize(Written) + " / " + HumanSize(Total);
			}
			return "";
		}
	}

	public string SpeedText
	{
		get
		{
			uint speedKbps = SpeedKbps;
			if (speedKbps < 1024)
			{
				if (speedKbps == 0)
				{
					return "";
				}
				return $"{SpeedKbps} KB/s";
			}
			return $"{(double)SpeedKbps / 1024.0:F1} MB/s";
		}
	}

	public static string HumanSize(ulong bytes)
	{
		if (bytes >= 1024)
		{
			double num = bytes;
			string[] array = new string[5] { "B", "KB", "MB", "GB", "TB" };
			int num2 = 0;
			while (num >= 1024.0 && num2 < array.Length - 1)
			{
				num /= 1024.0;
				num2++;
			}
			return $"{num:F1} {array[num2]}";
		}
		return $"{bytes} B";
	}
}
