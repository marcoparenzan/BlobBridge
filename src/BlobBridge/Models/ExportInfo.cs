namespace BlobBridge.Models;

/// <summary>
/// Export information for template rendering
/// </summary>
public class ExportInfo
{
    public string? Query { get; set; }
    public string? TableName { get; set; }
    public string Format { get; set; } = string.Empty;
    public string? Description { get; set; }
}
