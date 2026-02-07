namespace BlobBridge.Services.Exports;

/// <summary>
/// Result of an export operation
/// </summary>
public class SqlExportResult
{
    public bool Success { get; set; }
    public string BlobName { get; set; } = string.Empty;
    public string SourceName { get; set; } = string.Empty;
    public string DestinationName { get; set; } = string.Empty;
    public int RowsProcessed { get; set; }
    public long FileSize { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? ErrorMessage { get; set; }

    public TimeSpan Duration => EndTime - StartTime;
}
