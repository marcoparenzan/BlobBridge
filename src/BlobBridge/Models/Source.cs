using YamlDotNet.Serialization;

namespace BlobBridge.Models;

/// <summary>
/// Represents a data source (database connection)
/// </summary>
public class Source
{
    [YamlMember(Alias = "name")]
    public string Name { get; set; } = string.Empty;

    [YamlMember(Alias = "type")]
    public string Type { get; set; } = "SqlServer";

    [YamlMember(Alias = "connectionString")]
    public string? ConnectionString { get; set; }

    // Optional: Reference to identity for Azure SQL with Managed Identity/Service Principal
    [YamlMember(Alias = "identityName")]
    public string? IdentityName { get; set; }
}
