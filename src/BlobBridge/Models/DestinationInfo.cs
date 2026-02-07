namespace BlobBridge.Models;

/// <summary>
/// Destination information for template rendering
/// </summary>
public class DestinationInfo
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
}
