# Azure Storage Authentication Guide

BlobBridge supports multiple authentication methods for Azure Blob Storage destinations, allowing you to choose the most appropriate security model for your environment.

## Authentication Methods

### 1. Connection String (Traditional)

**Use Case:** Quick setup, development, testing  
**Security Level:** ⚠️ Low (contains account key)  
**Recommended For:** Development only

```yaml
destinations:
  - name: "dev-storage"
    type: "AzureBlobStorage"
    authMethod: "ConnectionString"
    connectionString: "DefaultEndpointsProtocol=https;AccountName=myaccount;AccountKey=mykey;EndpointSuffix=core.windows.net"
    containerName: "exports"
```

**Pros:**
- Simple to set up
- Works from anywhere
- No additional Azure configuration needed

**Cons:**
- Contains sensitive account key in configuration
- Key rotation requires config updates
- Less secure for production

---

### 2. Service Principal (Azure AD/Entra ID)

**Use Case:** Production environments, CI/CD pipelines, external services  
**Security Level:** ✅ High (token-based, can be rotated)  
**Recommended For:** Production

```yaml
destinations:
  - name: "prod-storage"
    type: "AzureBlobStorage"
    authMethod: "ServicePrincipal"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    tenantId: "00000000-0000-0000-0000-000000000000"
    clientId: "11111111-1111-1111-1111-111111111111"
    clientSecret: "your-client-secret"
    containerName: "exports"
```

**Setup Steps:**

1. **Create a Service Principal:**
   ```bash
   # Using Azure CLI
   az ad sp create-for-rbac --name "BlobBridge-app" --role "Storage Blob Data Contributor" \
     --scopes /subscriptions/{subscription-id}/resourceGroups/{resource-group}/providers/Microsoft.Storage/storageAccounts/{storage-account}
   ```

2. **Grant Storage Access:**
   ```bash
   # Assign Storage Blob Data Contributor role
   az role assignment create \
     --assignee {client-id} \
     --role "Storage Blob Data Contributor" \
     --scope /subscriptions/{subscription-id}/resourceGroups/{resource-group}/providers/Microsoft.Storage/storageAccounts/{storage-account}
   ```

3. **Use the credentials in configuration:**
   - `tenantId`: From Azure Portal → Azure Active Directory → Properties
   - `clientId`: Application (client) ID from service principal
   - `clientSecret`: Generated secret value
   - `storageAccountUrl`: `https://{storage-account-name}.blob.core.windows.net`

**Pros:**
- No account keys in configuration
- Supports secret rotation
- Fine-grained access control via Azure RBAC
- Audit logging through Azure AD

**Cons:**
- Requires Azure AD setup
- More complex initial configuration

---

### 3. Managed Identity (Best for Azure)

**Use Case:** Azure VMs, App Services, Container Instances, AKS  
**Security Level:** ✅✅ Highest (no secrets at all)  
**Recommended For:** Azure-hosted applications

#### System-Assigned Managed Identity

```yaml
destinations:
  - name: "prod-storage"
    type: "AzureBlobStorage"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    containerName: "exports"
```

**Setup Steps:**

1. **Enable System-Assigned Identity on Azure Resource:**
   ```bash
   # For Azure VM
   az vm identity assign --name myVM --resource-group myRG
   
   # For App Service
   az webapp identity assign --name myApp --resource-group myRG
   
   # For Container Instance
   az container create --name myContainer --resource-group myRG --assign-identity
   ```

2. **Grant Storage Access:**
   ```bash
   # Get the principal ID
   PRINCIPAL_ID=$(az vm identity show --name myVM --resource-group myRG --query principalId -o tsv)
   
   # Assign Storage Blob Data Contributor role
   az role assignment create \
     --assignee $PRINCIPAL_ID \
     --role "Storage Blob Data Contributor" \
     --scope /subscriptions/{subscription-id}/resourceGroups/{resource-group}/providers/Microsoft.Storage/storageAccounts/{storage-account}
   ```

#### User-Assigned Managed Identity

```yaml
destinations:
  - name: "prod-storage"
    type: "AzureBlobStorage"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    clientId: "22222222-2222-2222-2222-222222222222"  # User-assigned identity client ID
    containerName: "exports"
```

**Setup Steps:**

1. **Create User-Assigned Identity:**
   ```bash
   az identity create --name BlobBridge-identity --resource-group myRG
   ```

2. **Assign to Azure Resource:**
   ```bash
   # For Azure VM
   az vm identity assign --name myVM --resource-group myRG \
     --identities /subscriptions/{subscription-id}/resourceGroups/{resource-group}/providers/Microsoft.ManagedIdentity/userAssignedIdentities/BlobBridge-identity
   ```

3. **Grant Storage Access:**
   ```bash
   # Get the client ID
   CLIENT_ID=$(az identity show --name BlobBridge-identity --resource-group myRG --query clientId -o tsv)
   PRINCIPAL_ID=$(az identity show --name BlobBridge-identity --resource-group myRG --query principalId -o tsv)
   
   # Assign Storage Blob Data Contributor role
   az role assignment create \
     --assignee $PRINCIPAL_ID \
     --role "Storage Blob Data Contributor" \
     --scope /subscriptions/{subscription-id}/resourceGroups/{resource-group}/providers/Microsoft.Storage/storageAccounts/{storage-account}
   ```

**Pros:**
- No secrets in configuration at all
- Automatic credential management by Azure
- Most secure option
- No credential rotation needed

**Cons:**
- Only works on Azure resources
- Requires Azure RBAC setup

---

### 4. SAS Token (Shared Access Signature)

**Use Case:** Time-limited access, external sharing, fine-grained permissions  
**Security Level:** ⚠️ Medium (token can be revoked but is exposed)  
**Recommended For:** Temporary access scenarios

```yaml
destinations:
  - name: "temp-storage"
    type: "AzureBlobStorage"
    authMethod: "SasToken"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    sasToken: "sv=2023-01-03&ss=b&srt=sco&sp=rwdlacx&se=2024-12-31T23:59:59Z&st=2024-01-01T00:00:00Z&spr=https&sig=YourSignatureHere"
    containerName: "exports"
```

**Generate SAS Token:**

```bash
# Using Azure CLI
az storage container generate-sas \
  --account-name myaccount \
  --name exports \
  --permissions rwdlac \
  --expiry 2024-12-31T23:59:59Z \
  --https-only \
  --output tsv
```

Or using Azure Portal:
1. Navigate to Storage Account → Containers → Select container
2. Click "Shared access signature"
3. Configure permissions and expiry
4. Click "Generate SAS token and URL"
5. Copy the SAS token (without the `?` prefix)

**Pros:**
- Time-limited access
- Can be revoked
- Fine-grained permissions
- No Azure AD required

**Cons:**
- Token exposed in configuration
- Must be renewed before expiry
- Revocation requires regenerating storage account keys

---

## Required Azure Permissions

For **ServicePrincipal** and **ManagedIdentity** authentication methods, the identity must have one of these Azure RBAC roles:

| Role | Permissions | Use Case |
|------|-------------|----------|
| **Storage Blob Data Contributor** | Read, write, delete blobs | ✅ Recommended (read/write access) |
| Storage Blob Data Owner | Full access including ACLs | Admin scenarios |
| Storage Blob Data Reader | Read-only | Export verification only |

**Assign Role:**
```bash
az role assignment create \
  --assignee {principal-id-or-client-id} \
  --role "Storage Blob Data Contributor" \
  --scope /subscriptions/{subscription-id}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

---

## Security Best Practices

### 1. Use Managed Identity When Possible
For applications running on Azure, always prefer Managed Identity - it eliminates secrets entirely.

### 2. Use Service Principal for External Access
For CI/CD pipelines or on-premises servers, use Service Principal with Azure Key Vault for secret management.

### 3. Avoid Connection Strings in Production
Connection strings contain account keys - avoid using them in production environments.

### 4. Rotate Credentials Regularly
- Service Principal secrets: Rotate every 90 days
- SAS tokens: Use short expiration periods (hours/days, not months)
- Storage account keys: Rotate if connection strings are used

### 5. Use Azure Key Vault
Store sensitive credentials in Azure Key Vault and reference them:

```bash
# Store secret in Key Vault
az keyvault secret set --vault-name myKeyVault --name StorageClientSecret --value "my-secret"

# Reference in deployment (example with Azure App Service)
az webapp config appsettings set --name myApp --resource-group myRG \
  --settings ClientSecret="@Microsoft.KeyVault(VaultName=myKeyVault;SecretName=StorageClientSecret)"
```

### 6. Principle of Least Privilege
Grant only the minimum required permissions:
- For exports only: **Storage Blob Data Contributor** on specific container
- Avoid account-level or subscription-level permissions

---

## Troubleshooting

### "This request is not authorized"

**Cause:** Identity doesn't have required permissions.

**Solution:**
```bash
# Verify role assignment
az role assignment list --assignee {principal-id} --scope {storage-account-scope}

# Add role if missing
az role assignment create --assignee {principal-id} --role "Storage Blob Data Contributor" --scope {storage-account-scope}
```

### "The specified resource does not exist"

**Cause:** Invalid storage account URL or container name.

**Solution:**
- Verify `storageAccountUrl` format: `https://{account-name}.blob.core.windows.net`
- Check container name exists or will be created automatically

### "ManagedIdentityCredential authentication failed"

**Cause:** Managed identity not enabled on Azure resource or wrong client ID.

**Solution:**
```bash
# Check if managed identity is enabled
az vm identity show --name myVM --resource-group myRG

# Enable if not present
az vm identity assign --name myVM --resource-group myRG
```

### "The remote certificate is invalid"

**Cause:** SSL/TLS certificate validation issue.

**Solution:** Ensure `storageAccountUrl` uses HTTPS and certificate is valid.

---

## Example Configurations

### Development Setup (Connection String)
```yaml
destinations:
  - name: "dev"
    type: "AzureBlobStorage"
    authMethod: "ConnectionString"
    connectionString: "UseDevelopmentStorage=true"  # Azurite emulator
    containerName: "dev-exports"
```

### Production Setup (Managed Identity on Azure VM)
```yaml
destinations:
  - name: "prod"
    type: "AzureBlobStorage"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://prodstorageaccount.blob.core.windows.net"
    containerName: "prod-exports"
```

### CI/CD Pipeline (Service Principal)
```yaml
destinations:
  - name: "cicd"
    type: "AzureBlobStorage"
    authMethod: "ServicePrincipal"
    storageAccountUrl: "https://cicdstorageaccount.blob.core.windows.net"
    tenantId: "${AZURE_TENANT_ID}"  # From environment variable
    clientId: "${AZURE_CLIENT_ID}"
    clientSecret: "${AZURE_CLIENT_SECRET}"
    containerName: "pipeline-exports"
```

---

## References

- [Azure Blob Storage Documentation](https://docs.microsoft.com/en-us/azure/storage/blobs/)
- [Azure Identity Library](https://docs.microsoft.com/en-us/dotnet/api/overview/azure/identity-readme)
- [Managed Identities for Azure Resources](https://docs.microsoft.com/en-us/azure/active-directory/managed-identities-azure-resources/)
- [Azure RBAC Roles](https://docs.microsoft.com/en-us/azure/role-based-access-control/built-in-roles)

