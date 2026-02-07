using BlobBridge.Models;
using System.Text.Json;
using YamlDotNet.Serialization;

namespace BlobBridge.Services.Utilities;

/// <summary>
/// Provides serialization methods for row data across different export formats
/// </summary>
public static class RowSerializer
{
    /// <summary>
    /// Serializes a collection of rows to the specified format
    /// </summary>
    /// <param name="rows">The rows to serialize</param>
    /// <param name="format">The target format (Json, Yaml)</param>
    /// <returns>Serialized string representation of all rows</returns>
    public static string SerializeRows(IEnumerable<Dictionary<string, object?>> rows, ExportFormat format)
    {
        return format switch
        {
            ExportFormat.Json => JsonSerializer.Serialize(rows, new JsonSerializerOptions
            {
                WriteIndented = false,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never
            }),
            ExportFormat.Yaml => new SerializerBuilder()
                .Build()
                .Serialize(rows),
            _ => throw new NotSupportedException($"Format {format} is not supported for row serialization")
        };
    }

    /// <summary>
    /// Gets the appropriate MIME content type for the specified format
    /// </summary>
    /// <param name="format">The export format</param>
    /// <returns>MIME content type string</returns>
    public static string GetContentType(ExportFormat format)
    {
        return format switch
        {
            ExportFormat.Json => "application/json",
            ExportFormat.Yaml => "application/x-yaml",
            ExportFormat.Parquet => "application/octet-stream",
            _ => "application/octet-stream"
        };
    }
}
