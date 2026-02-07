using BlobBridge.Models;

namespace BlobBridge.Services.Utilities;

/// <summary>
/// Provides format parsing utilities for export handlers
/// </summary>
public static class FormatParser
{
    /// <summary>
    /// Parses the format string from the export configuration
    /// </summary>
    /// <param name="formatString">The format string (e.g., "json", "yaml", "parquet")</param>
    /// <param name="defaultFormat">The default format to use if parsing fails</param>
    /// <returns>The parsed ExportFormat</returns>
    public static ExportFormat ParseFormat(string formatString, ExportFormat defaultFormat = ExportFormat.Json)
    {
        if (string.IsNullOrWhiteSpace(formatString))
            return defaultFormat;

        return formatString.ToLowerInvariant() switch
        {
            "json" => ExportFormat.Json,
            "yaml" or "yml" => ExportFormat.Yaml,
            "parquet" => ExportFormat.Parquet,
            _ => defaultFormat
        };
    }
}
