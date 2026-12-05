namespace HuaweiShare.Services;

public delegate void ProgressCallback(nint userData, TransferPhase phase, ulong written, ulong total, uint speedKbps, nint message);
