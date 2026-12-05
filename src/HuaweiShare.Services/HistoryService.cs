using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace HuaweiShare.Services;

public static class HistoryService
{
	public static string LogPath
	{
		get
		{
			try
			{
				return EngineApi.ReadString(EngineApi.hse_history_path()) ?? FallbackPath();
			}
			catch
			{
				return FallbackPath();
			}
		}
	}

	private static string FallbackPath()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HiShare", "transfers.log");
	}

	public static List<TransferRecord> Read(int limit = 200)
	{
		string logPath = LogPath;
		if (!File.Exists(logPath))
		{
			return new List<TransferRecord>();
		}
		string[] array;
		try
		{
			array = File.ReadAllLines(logPath);
		}
		catch
		{
			return new List<TransferRecord>();
		}
		List<TransferRecord> list = new List<TransferRecord>();
		string[] array2 = array;
		foreach (string text in array2)
		{
			if (!string.IsNullOrWhiteSpace(text) && !text.StartsWith("时间\t"))
			{
				string[] array3 = text.Split('\t');
				if (array3.Length >= 10)
				{
					list.Add(new TransferRecord(array3[0], array3[1], array3[2], array3[3], array3[4], array3[5], array3[6], array3[7], array3[8], array3[9]));
				}
			}
		}
		list.Reverse();
		if (limit <= 0)
		{
			return list;
		}
		return list.Take(limit).ToList();
	}

	public static (int Total, int Success, ulong Bytes, double AvgSpeed) Summarize(IEnumerable<TransferRecord> records)
	{
		List<TransferRecord> list = records.ToList();
		int item = list.Count((TransferRecord r) => r.IsSuccess);
		ulong num = 0uL;
		double num2 = 0.0;
		int num3 = 0;
		foreach (TransferRecord item2 in list)
		{
			if (TryParseSize(item2.Size, out var bytes))
			{
				num += bytes;
			}
			if (item2.Speed.EndsWith("MB/s", StringComparison.Ordinal) && double.TryParse(item2.Speed.Replace(" MB/s", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				num2 += result;
				num3++;
			}
		}
		return (Total: list.Count, Success: item, Bytes: num, AvgSpeed: (num3 == 0) ? 0.0 : (num2 / (double)num3));
	}

	private static bool TryParseSize(string text, out ulong bytes)
	{
		bytes = 0uL;
		string[] array = text.Split(' ');
		if (array.Length != 2)
		{
			return false;
		}
		if (!double.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return false;
		}
		ulong num = array[1] switch
		{
			"B" => 1uL, 
			"KB" => 1024uL, 
			"MB" => 1048576uL, 
			"GB" => 1073741824uL, 
			_ => 0uL, 
		};
		if (num == 0L)
		{
			return false;
		}
		bytes = (ulong)(result * (double)num);
		return true;
	}
}
