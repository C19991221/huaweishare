namespace HuaweiShare.Services;

public sealed record TransferRecord(string Time, string Direction, string Peer, string Result, string FileCount, string Size, string Duration, string Speed, string Files, string Note)
{
	public bool IsSuccess => Result == "成功";

	public string DirectionGlyph
	{
		get
		{
			string direction = Direction;
			if (!(direction == "发送"))
			{
				if (direction == "接收")
				{
					return "\ue896";
				}
				return "\ue72a";
			}
			return "\ue724";
		}
	}
}
