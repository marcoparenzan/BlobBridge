namespace BlobBridge.Services;

/// <summary>
/// Progress information for export operations
/// </summary>
public class ExportProgress
{
    public string Stage { get; set; } = string.Empty;
    public int Percentage { get; set; }
}
