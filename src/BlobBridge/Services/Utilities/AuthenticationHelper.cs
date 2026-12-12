using Azure.Core;
using Azure.Identity;
using BlobBridge.Models;

namespace BlobBridge.Services.Utilities;

/// <summary>
/// Helper class for creating Azure authentication credentials
/// </summary>
public static class AuthenticationHelper
{
    /// <summary>True for the authentication methods that sign in with a Microsoft Entra identity.</summary>
    public static bool IsTokenMethod(string authMethod) =>
        authMethod.ToLowerInvariant() is "identity" or "serviceprincipal" or "managedidentity";

    /// <summary>
    /// The credential of a destination: a named identity (<c>Identity</c>), or the values written on the
    /// destination itself (<c>ServicePrincipal</c>, <c>ManagedIdentity</c>).
    /// </summary>
    public static TokenCredential CredentialFor(Destination destination, Identity[]? identities)
    {
        if (destination.AuthMethod.Equals("identity", StringComparison.OrdinalIgnoreCase))
            return CreateCredential(ResolveIdentity(destination.IdentityName, identities, destination.Name));

        return CreateCredential(new Identity
        {
            Name = destination.Name,
            Type = destination.AuthMethod,
            TenantId = destination.TenantId,
            ClientId = destination.ClientId,
            ClientSecret = destination.ClientSecret,
            ManagedIdentityClientId = destination.ManagedIdentityClientId,
        });
    }

    /// <summary>
    /// Creates a TokenCredential from an Identity configuration
    /// </summary>
    public static TokenCredential CreateCredential(Identity identity)
    {
        switch (identity.Type.ToLowerInvariant())
        {
            case "serviceprincipal":
                if (string.IsNullOrEmpty(identity.TenantId) || string.IsNullOrEmpty(identity.ClientId) || string.IsNullOrEmpty(identity.ClientSecret))
                    throw new InvalidOperationException($"Identity '{identity.Name}': TenantId, ClientId, and ClientSecret are required for ServicePrincipal");
                return new ClientSecretCredential(identity.TenantId, identity.ClientId, identity.ClientSecret);

            case "managedidentity":
                // A user-assigned identity is named by its client id, otherwise the system-assigned one is used.
                var clientId = string.IsNullOrEmpty(identity.ManagedIdentityClientId) ? identity.ClientId : identity.ManagedIdentityClientId;
                return new ManagedIdentityCredential(string.IsNullOrEmpty(clientId)
                    ? ManagedIdentityId.SystemAssigned
                    : ManagedIdentityId.FromUserAssignedClientId(clientId));

            default:
                throw new NotSupportedException($"Identity type '{identity.Type}' is not supported");
        }
    }

    /// <summary>
    /// Resolves an identity by name from the provided list
    /// </summary>
    public static Identity ResolveIdentity(string? identityName, Identity[]? identities, string owner) =>
        identities?.FirstOrDefault(i => i.Name == identityName)
        ?? throw new InvalidOperationException($"'{owner}': Identity '{identityName}' not found");

    /// <summary>
    /// Formats a namespace to fully qualified domain name
    /// </summary>
    public static string FormatNamespace(string namespaceValue, string suffix) =>
        namespaceValue.Contains('.') ? namespaceValue : $"{namespaceValue}.{suffix}";
}
