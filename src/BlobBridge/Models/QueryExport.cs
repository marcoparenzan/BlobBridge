using YamlDotNet.Serialization;

namespace BlobBridge.Models;

/// <summary>
/// Represents a query/table export configuration
/// </summary>
public class QueryExport
{
    [YamlMember(Alias = "sourceName")]
    public string SourceName { get; set; } = string.Empty;

    [YamlMember(Alias = "query")]
    public string? Query { get; set; }

    [YamlMember(Alias = "tableName")]
    public string? TableName { get; set; }

    [YamlMember(Alias = "destinationName")]
    public string DestinationName { get; set; } = string.Empty;

    [YamlMember(Alias = "outputName")]
    public string OutputName { get; set; } = string.Empty;

    [YamlMember(Alias = "description")]
    public string? Description { get; set; }

    [YamlMember(Alias = "format")]
    public string Format { get; set; } = "parquet";
}
