using YamlDotNet.Serialization;

namespace BlobBridge.Models;

/// <summary>
/// Root configuration for BlobBridge exports
/// </summary>
public class ExportConfiguration
{
    [YamlMember(Alias = "identities")]
    public Identity[] Identities { get; set; } = [];

    [YamlMember(Alias = "sources")]
    public Source[] Sources { get; set; } = [];

    [YamlMember(Alias = "destinations")]
    public Destination[] Destinations { get; set; } = [];

    [YamlMember(Alias = "batchSize")]
    public int BatchSize { get; set; } = 1000;

    [YamlMember(Alias = "parameters")]
    public Dictionary<string, string>? Parameters { get; set; }

    [YamlMember(Alias = "exports")]
    public QueryExport[] Exports { get; set; } = [];
}
