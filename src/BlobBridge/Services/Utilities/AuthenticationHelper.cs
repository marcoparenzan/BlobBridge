using Azure.Core;
using Azure.Identity;
using BlobBridge.Models;

namespace BlobBridge.Services.Utilities;

/// <summary>
/// Helper class for creating Azure authentication credentials
/// </summary>
public static class AuthenticationHelper
{
    /// <summary>
    /// Creates a TokenCredential from an Identity configuration
    /// </summary>
    public static TokenCredential CreateCredential(Identity identity)
    {
        var identityType = identity.Type.ToLowerInvariant();

        return identityType switch
        {
            "serviceprincipal" => CreateServicePrincipalCredential(identity),
            "managedidentity" => CreateManagedIdentityCredential(identity),
            _ => throw new NotSupportedException($"Identity type '{identity.Type}' is not supported")
        };
    }

    private static TokenCredential CreateServicePrincipalCredential(Identity identity)
    {
        if (string.IsNullOrEmpty(identity.TenantId) || 
            string.IsNullOrEmpty(identity.ClientId) || 
            string.IsNullOrEmpty(identity.ClientSecret))
        {
            throw new InvalidOperationException(
                $"Identity '{identity.Name}': TenantId, ClientId, and ClientSecret are required for ServicePrincipal");
        }

        return new ClientSecretCredential(
            identity.TenantId,
            identity.ClientId,
            identity.ClientSecret
        );
    }

    private static TokenCredential CreateManagedIdentityCredential(Identity identity)
    {
        // Use user-assigned managed identity if clientId is provided, otherwise use system-assigned
        return string.IsNullOrEmpty(identity.ManagedIdentityClientId)
            ? new ManagedIdentityCredential()
            : new ManagedIdentityCredential(identity.ManagedIdentityClientId);
    }

    /// <summary>
    /// Resolves an identity by name from the provided list
    /// </summary>
    public static Identity ResolveIdentity(string identityName, Identity[] identities, string destinationName)
    {
        var identity = identities?.FirstOrDefault(i => i.Name == identityName);
        if (identity == null)
        {
            throw new InvalidOperationException(
                $"Destination '{destinationName}': Identity '{identityName}' not found");
        }
        return identity;
    }

    /// <summary>
    /// Formats a namespace to fully qualified domain name
    /// </summary>
    public static string FormatNamespace(string namespaceValue, string suffix)
    {
        return namespaceValue.Contains(".")
            ? namespaceValue
            : $"{namespaceValue}.{suffix}";
    }
}
