using YamlDotNet.Serialization;

namespace BlobBridge.Models;

/// <summary>
/// Represents an Azure/Cloud identity for authentication
/// </summary>
public class Identity
{
    [YamlMember(Alias = "name")]
    public string Name { get; set; } = string.Empty;

    [YamlMember(Alias = "type")]
    public string Type { get; set; } = "ServicePrincipal";

    // For Service Principal
    [YamlMember(Alias = "tenantId")]
    public string? TenantId { get; set; }

    [YamlMember(Alias = "clientId")]
    public string? ClientId { get; set; }

    [YamlMember(Alias = "clientSecret")]
    public string? ClientSecret { get; set; }

    // For Managed Identity (user-assigned)
    [YamlMember(Alias = "managedIdentityClientId")]
    public string? ManagedIdentityClientId { get; set; }
}
