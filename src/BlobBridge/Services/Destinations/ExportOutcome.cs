namespace BlobBridge.Services.Destinations;

/// <summary>What a destination received.</summary>
public sealed record ExportOutcome(int Rows, long Bytes);
