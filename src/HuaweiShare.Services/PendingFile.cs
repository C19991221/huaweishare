namespace HuaweiShare.Services;

public sealed class PendingFile
{
	public string Path { get; init; } = "";

	public string Name { get; init; } = "";

	public ulong Size { get; init; }

	public bool IsFolder { get; init; }

	public string SizeText
	{
		get
		{
			if (!IsFolder)
			{
				return SendProgress.HumanSize(Size);
			}
			return "文件夹";
		}
	}

	public string Glyph
	{
		get
		{
			if (!IsFolder)
			{
				return "\ue7c3";
			}
			return "\ue8b7";
		}
	}
}
