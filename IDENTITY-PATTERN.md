# Identity-Based Authentication Pattern

This document describes the **identity-based authentication pattern** introduced in BlobBridge, which centralizes credential management and enables credential reuse across multiple destinations and sources.

## Overview

Instead of specifying authentication credentials directly in each destination, you can now:

1. **Define identities once** in an `identities` section
2. **Reference identities by name** in destinations (and sources)
3. **Reuse the same identity** across multiple destinations
4. **Manage credentials centrally** in one place

## Benefits

### 1. **Credential Reuse**
Define a Service Principal once, use it for multiple storage accounts:
```yaml
identities:
  - name: "my-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."

destinations:
  - name: "storage1"
    authMethod: "Identity"
    identityName: "my-sp"  # Reuse
    storageAccountUrl: "https://account1.blob.core.windows.net"
    containerName: "exports"
    
  - name: "storage2"
    authMethod: "Identity"
    identityName: "my-sp"  # Same identity
    storageAccountUrl: "https://account2.blob.core.windows.net"
    containerName: "exports"
```

### 2. **Centralized Management**
Change credentials in one place, affects all destinations using that identity.

### 3. **Better Organization**
Separate **what** (destination configuration) from **how** (authentication).

### 4. **Future Extensibility**
Support for identity-based source authentication (e.g., Azure SQL with Managed Identity).

---

## Configuration Structure

### Identities Section

```yaml
identities:
  - name: "identity-name"          # Unique identifier
    type: "ServicePrincipal|ManagedIdentity"
    
    # For ServicePrincipal:
    tenantId: "tenant-guid"
    clientId: "client-guid"
    clientSecret: "secret-value"
    
    # For ManagedIdentity (user-assigned):
    managedIdentityClientId: "client-guid"  # Optional: omit for system-assigned
```

### Using Identity in Destination

```yaml
destinations:
  - name: "my-destination"
    type: "AzureBlobStorage"
    authMethod: "Identity"          # Use identity-based auth
    identityName: "identity-name"   # Reference to identity above
    storageAccountUrl: "https://account.blob.core.windows.net"
    containerName: "container-name"
```

---

## Complete Examples

### Example 1: Service Principal for Production & Archive

```yaml
# Define identities once
identities:
  - name: "prod-sp"
    type: "ServicePrincipal"
    tenantId: "tenant-id"
    clientId: "prod-client-id"
    clientSecret: "prod-secret"
    
  - name: "archive-sp"
    type: "ServicePrincipal"
    tenantId: "tenant-id"
    clientId: "archive-client-id"
    clientSecret: "archive-secret"

# Reference identities in destinations
destinations:
  - name: "prod-hot"
    authMethod: "Identity"
    identityName: "prod-sp"
    storageAccountUrl: "https://prodaccount.blob.core.windows.net"
    containerName: "hot-data"
    
  - name: "prod-cold"
    authMethod: "Identity"
    identityName: "prod-sp"  # Same SP, different container
    storageAccountUrl: "https://prodaccount.blob.core.windows.net"
    containerName: "cold-data"
    
  - name: "archive"
    authMethod: "Identity"
    identityName: "archive-sp"  # Different SP
    storageAccountUrl: "https://archiveaccount.blob.core.windows.net"
    containerName: "archive"
```

### Example 2: Managed Identity on Azure

```yaml
identities:
  # System-assigned MI (no secrets!)
  - name: "system-mi"
    type: "ManagedIdentity"
    
  # User-assigned MI
  - name: "user-mi"
    type: "ManagedIdentity"
    managedIdentityClientId: "user-assigned-client-id"

destinations:
  - name: "storage-system-mi"
    authMethod: "Identity"
    identityName: "system-mi"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    containerName: "system-exports"
    
  - name: "storage-user-mi"
    authMethod: "Identity"
    identityName: "user-mi"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    containerName: "user-exports"
```

### Example 3: Mixed Authentication Methods

```yaml
identities:
  - name: "my-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."

destinations:
  # Development: Connection String (simple)
  - name: "dev"
    authMethod: "ConnectionString"
    connectionString: "..."
    containerName: "dev-exports"
    
  # Production: Service Principal (secure)
  - name: "prod"
    authMethod: "Identity"
    identityName: "my-sp"
    storageAccountUrl: "https://prod.blob.core.windows.net"
    containerName: "prod-exports"
    
  # Temporary: SAS Token (time-limited)
  - name: "temp"
    authMethod: "SasToken"
    storageAccountUrl: "https://temp.blob.core.windows.net"
    sasToken: "..."
    containerName: "temp-exports"
```

---

## Backward Compatibility

### Old Pattern (Still Supported)

```yaml
destinations:
  - name: "prod"
    authMethod: "ServicePrincipal"
    storageAccountUrl: "..."
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."
    containerName: "exports"
```

### New Pattern (Recommended)

```yaml
identities:
  - name: "my-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."

destinations:
  - name: "prod"
    authMethod: "Identity"
    identityName: "my-sp"
    storageAccountUrl: "..."
    containerName: "exports"
```

Both patterns are fully supported. The new pattern is recommended for better organization and credential reuse.

---

## Identity Types

### Service Principal

```yaml
identities:
  - name: "my-sp"
    type: "ServicePrincipal"
    tenantId: "00000000-0000-0000-0000-000000000000"
    clientId: "11111111-1111-1111-1111-111111111111"
    clientSecret: "your-client-secret"
```

**Setup:**
```bash
# Create Service Principal
az ad sp create-for-rbac --name "BlobBridge-sp" \
  --role "Storage Blob Data Contributor" \
  --scopes /subscriptions/{sub}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

### Managed Identity - System-Assigned

```yaml
identities:
  - name: "system-mi"
    type: "ManagedIdentity"
    # No managedIdentityClientId for system-assigned
```

**Setup:**
```bash
# Enable on Azure VM
az vm identity assign --name myVM --resource-group myRG

# Get principal ID
PRINCIPAL_ID=$(az vm identity show --name myVM --resource-group myRG --query principalId -o tsv)

# Assign role
az role assignment create \
  --assignee $PRINCIPAL_ID \
  --role "Storage Blob Data Contributor" \
  --scope /subscriptions/{sub}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

### Managed Identity - User-Assigned

```yaml
identities:
  - name: "user-mi"
    type: "ManagedIdentity"
    managedIdentityClientId: "22222222-2222-2222-2222-222222222222"
```

**Setup:**
```bash
# Create user-assigned identity
az identity create --name BlobBridge-identity --resource-group myRG

# Get IDs
CLIENT_ID=$(az identity show --name BlobBridge-identity --resource-group myRG --query clientId -o tsv)
PRINCIPAL_ID=$(az identity show --name BlobBridge-identity --resource-group myRG --query principalId -o tsv)

# Assign to VM
az vm identity assign --name myVM --resource-group myRG \
  --identities /subscriptions/{sub}/resourceGroups/myRG/providers/Microsoft.ManagedIdentity/userAssignedIdentities/BlobBridge-identity

# Assign role
az role assignment create \
  --assignee $PRINCIPAL_ID \
  --role "Storage Blob Data Contributor" \
  --scope /subscriptions/{sub}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

---

## Use Cases

### Multi-Environment with Separate Credentials

```yaml
identities:
  - name: "dev-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "dev-client-id"
    clientSecret: "dev-secret"
    
  - name: "prod-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "prod-client-id"
    clientSecret: "prod-secret"

destinations:
  - name: "dev-storage"
    authMethod: "Identity"
    identityName: "dev-sp"
    storageAccountUrl: "https://devaccount.blob.core.windows.net"
    containerName: "exports"
    
  - name: "prod-storage"
    authMethod: "Identity"
    identityName: "prod-sp"
    storageAccountUrl: "https://prodaccount.blob.core.windows.net"
    containerName: "exports"
```

### Multi-Region with Same Credentials

```yaml
identities:
  - name: "global-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."

destinations:
  - name: "us-east"
    authMethod: "Identity"
    identityName: "global-sp"
    storageAccountUrl: "https://useast.blob.core.windows.net"
    containerName: "exports"
    
  - name: "eu-west"
    authMethod: "Identity"
    identityName: "global-sp"
    storageAccountUrl: "https://euwest.blob.core.windows.net"
    containerName: "exports"
```

### Hot/Cold/Archive Tiers

```yaml
identities:
  - name: "storage-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."

destinations:
  - name: "hot"
    authMethod: "Identity"
    identityName: "storage-sp"
    storageAccountUrl: "https://hotaccount.blob.core.windows.net"
    containerName: "hot-tier"
    
  - name: "cool"
    authMethod: "Identity"
    identityName: "storage-sp"
    storageAccountUrl: "https://coolaccount.blob.core.windows.net"
    containerName: "cool-tier"
    
  - name: "archive"
    authMethod: "Identity"
    identityName: "storage-sp"
    storageAccountUrl: "https://archiveaccount.blob.core.windows.net"
    containerName: "archive-tier"
```

---

## Security Considerations

### 1. **Secret Management**
Store Service Principal secrets in Azure Key Vault:
```bash
az keyvault secret set --vault-name myVault --name SPClientSecret --value "secret-value"
```

Reference in config (requires external secret injection):
```yaml
identities:
  - name: "my-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "${SP_CLIENT_SECRET}"  # From environment variable
```

### 2. **Least Privilege**
Grant only required permissions:
- **Storage Blob Data Contributor** for read/write
- Scope to specific storage account or container

### 3. **Managed Identity Preferred**
For Azure-hosted applications, always use Managed Identity (no secrets).

### 4. **Credential Rotation**
Update identity credentials in one place, automatically applies to all destinations using that identity.

---

## Future Source Support

The identity pattern is designed to support source authentication in the future:

```yaml
identities:
  - name: "azure-sql-mi"
    type: "ManagedIdentity"

sources:
  - name: "azure-sql"
    type: "SqlServer"
    identityName: "azure-sql-mi"  # Future support
    # No connection string needed
```

This will enable passwordless authentication to Azure SQL Database using Managed Identity.

---

## Migration Guide

### From Old Pattern

**Before:**
```yaml
destinations:
  - name: "prod1"
    authMethod: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."
    storageAccountUrl: "..."
    containerName: "c1"
    
  - name: "prod2"
    authMethod: "ServicePrincipal"
    tenantId: "..."  # Duplicate credentials!
    clientId: "..."
    clientSecret: "..."
    storageAccountUrl: "..."
    containerName: "c2"
```

**After:**
```yaml
identities:
  - name: "prod-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."

destinations:
  - name: "prod1"
    authMethod: "Identity"
    identityName: "prod-sp"
    storageAccountUrl: "..."
    containerName: "c1"
    
  - name: "prod2"
    authMethod: "Identity"
    identityName: "prod-sp"  # Reuse!
    storageAccountUrl: "..."
    containerName: "c2"
```

---

## Examples

See complete working examples:
- [config.identity-example.yaml](config.identity-example.yaml) - Full identity pattern examples
- [QUICKSTART-AUTH.md](QUICKSTART-AUTH.md) - Quick start guides for each auth method
- [AUTHENTICATION.md](AUTHENTICATION.md) - Comprehensive authentication guide

---

## Summary

The identity-based authentication pattern provides:

✅ **Credential Reuse** - Define once, use many times  
✅ **Centralized Management** - Update in one place  
✅ **Better Organization** - Separate config from credentials  
✅ **Flexibility** - Mix authentication methods as needed  
✅ **Future-Proof** - Designed for source authentication support  
✅ **Backward Compatible** - Old pattern still works  

**Recommended:** Use the identity pattern for production deployments to simplify credential management and improve security.

