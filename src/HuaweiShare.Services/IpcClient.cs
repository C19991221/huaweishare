using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;

namespace HuaweiShare.Services;

public static class IpcClient
{
	/// <summary>
	/// 把文件转给已经在跑的实例。
	/// <paramref name="target"/> 是右键菜单点的那台设备（「地址:端口」），
	/// 空串表示让对面自己决定发给谁（会弹选择框）。
	/// </summary>
	public static bool SendFiles(IEnumerable<string> raw, string? target = null)
	{
		string[] array = Ipc.NormalizeFiles(raw);
		if (array.Length == 0)
		{
			return false;
		}
		List<string> lines = new List<string>(array.Length + 2);
		if (!string.IsNullOrWhiteSpace(target))
		{
			// 第一行必须是 cmd: 或路径，所以目标地址单独占一行，
			// 服务端看到 "to:" 前缀就知道这是收件人。
			lines.Add(target.Trim() == Ipc.PickMarker ? "pick:1" : "to:" + target.Trim());
		}
		lines.AddRange(array);
		return Send(lines);
	}

	public static bool SendCommand(string command)
	{
		if (string.IsNullOrWhiteSpace(command))
		{
			return false;
		}
		return Send(new string[1] { "cmd:" + command.Trim() });
	}

	private static bool Send(IEnumerable<string> lines)
	{
		try
		{
			using NamedPipeClientStream namedPipeClientStream = new NamedPipeClientStream(".", "HuaweiShare.Pipe.v1", PipeDirection.Out);
			namedPipeClientStream.Connect(3000);
			using StreamWriter streamWriter = new StreamWriter(namedPipeClientStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			foreach (string line in lines)
			{
				streamWriter.WriteLine(line);
			}
			streamWriter.Flush();
			return true;
		}
		catch
		{
			return false;
		}
	}
}
