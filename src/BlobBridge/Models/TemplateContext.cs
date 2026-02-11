namespace BlobBridge.Models;

/// <summary>
/// Context object for Scriban templates used in outputName
/// </summary>
public class TemplateContext
{
    /// <summary>
    /// Current export configuration
    /// </summary>
    public ExportInfo Export { get; set; } = new();

    /// <summary>
    /// Source database information
    /// </summary>
    public SourceInfo Source { get; set; } = new();

    /// <summary>
    /// Destination storage information
    /// </summary>
    public DestinationInfo Destination { get; set; } = new();

    /// <summary>
    /// Current timestamp using NodaTime
    /// </summary>
    public DateTimeInfo Now { get; set; } = new();

    /// <summary>
    /// Current UTC timestamp
    /// </summary>
    public DateTimeInfo UtcNow { get; set; } = new();

    /// <summary>
    /// Custom parameters passed from command line
    /// </summary>
    public Dictionary<string, string> Parameters { get; set; } = new();
}
