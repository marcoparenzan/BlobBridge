# Quick Start Authentication Examples

This file contains minimal working examples for each authentication method.

## 1. Connection String (Traditional)

**File: `config-connectionstring.yaml`**
```yaml
sources:
  - name: "mydb"
    type: "SqlServer"
    connectionString: "Server=myserver.database.windows.net;Database=mydb;User Id=user;Password=pass;"

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    authMethod: "ConnectionString"
    connectionString: "DefaultEndpointsProtocol=https;AccountName=myaccount;AccountKey=mykey;EndpointSuffix=core.windows.net"
    containerName: "exports"

batchSize: 1000

exports:
  - sourceName: "mydb"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "customers.parquet"
    format: "parquet"
```

**Run:**
```bash
BlobBridge config-connectionstring.yaml
```

---

## 2. Service Principal (Production Recommended)

**Prerequisites:**
```bash
# Create service principal and assign role
az ad sp create-for-rbac --name "BlobBridge-sp" \
  --role "Storage Blob Data Contributor" \
  --scopes /subscriptions/{subscription-id}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

**File: `config-serviceprincipal.yaml`**
```yaml
sources:
  - name: "mydb"
    type: "SqlServer"
    connectionString: "Server=myserver.database.windows.net;Database=mydb;User Id=user;Password=pass;"

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    authMethod: "ServicePrincipal"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    tenantId: "00000000-0000-0000-0000-000000000000"
    clientId: "11111111-1111-1111-1111-111111111111"
    clientSecret: "your-client-secret"
    containerName: "exports"

batchSize: 1000

exports:
  - sourceName: "mydb"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "customers.parquet"
    format: "parquet"
```

**Run:**
```bash
BlobBridge config-serviceprincipal.yaml
```

---

## 3. Managed Identity - System Assigned (Azure VM/App Service)

**Prerequisites:**
```bash
# Enable managed identity on Azure VM
az vm identity assign --name myVM --resource-group myRG

# Get principal ID
PRINCIPAL_ID=$(az vm identity show --name myVM --resource-group myRG --query principalId -o tsv)

# Assign Storage Blob Data Contributor role
az role assignment create \
  --assignee $PRINCIPAL_ID \
  --role "Storage Blob Data Contributor" \
  --scope /subscriptions/{subscription-id}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

**File: `config-managedidentity.yaml`**
```yaml
sources:
  - name: "mydb"
    type: "SqlServer"
    connectionString: "Server=myserver.database.windows.net;Database=mydb;User Id=user;Password=pass;"

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    containerName: "exports"

batchSize: 1000

exports:
  - sourceName: "mydb"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "customers.parquet"
    format: "parquet"
```

**Run (on Azure VM/App Service):**
```bash
BlobBridge config-managedidentity.yaml
```

---

## 4. Managed Identity - User Assigned

**Prerequisites:**
```bash
# Create user-assigned managed identity
az identity create --name BlobBridge-identity --resource-group myRG

# Assign to VM
az vm identity assign --name myVM --resource-group myRG \
  --identities /subscriptions/{subscription-id}/resourceGroups/myRG/providers/Microsoft.ManagedIdentity/userAssignedIdentities/BlobBridge-identity

# Get client ID and principal ID
CLIENT_ID=$(az identity show --name BlobBridge-identity --resource-group myRG --query clientId -o tsv)
PRINCIPAL_ID=$(az identity show --name BlobBridge-identity --resource-group myRG --query principalId -o tsv)

# Assign Storage Blob Data Contributor role
az role assignment create \
  --assignee $PRINCIPAL_ID \
  --role "Storage Blob Data Contributor" \
  --scope /subscriptions/{subscription-id}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

**File: `config-managedidentity-user.yaml`**
```yaml
sources:
  - name: "mydb"
    type: "SqlServer"
    connectionString: "Server=myserver.database.windows.net;Database=mydb;User Id=user;Password=pass;"

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    clientId: "22222222-2222-2222-2222-222222222222"  # User-assigned identity client ID
    containerName: "exports"

batchSize: 1000

exports:
  - sourceName: "mydb"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "customers.parquet"
    format: "parquet"
```

**Run (on Azure VM/App Service):**
```bash
BlobBridge config-managedidentity-user.yaml
```

---

## 5. SAS Token (Time-Limited Access)

**Prerequisites:**
```bash
# Generate SAS token with Azure CLI
az storage container generate-sas \
  --account-name myaccount \
  --name exports \
  --permissions rwdlac \
  --expiry 2024-12-31T23:59:59Z \
  --https-only \
  --auth-mode key \
  --account-key "your-account-key" \
  --output tsv
```

**File: `config-sastoken.yaml`**
```yaml
sources:
  - name: "mydb"
    type: "SqlServer"
    connectionString: "Server=myserver.database.windows.net;Database=mydb;User Id=user;Password=pass;"

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    authMethod: "SasToken"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    sasToken: "sv=2023-01-03&ss=b&srt=sco&sp=rwdlacx&se=2024-12-31T23:59:59Z&st=2024-01-01T00:00:00Z&spr=https&sig=YourSignatureHere"
    containerName: "exports"

batchSize: 1000

exports:
  - sourceName: "mydb"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "customers.parquet"
    format: "parquet"
```

**Run:**
```bash
BlobBridge config-sastoken.yaml
```

---

## Environment Variables for Sensitive Data

To avoid hardcoding secrets, use environment variables:

**File: `config-env.yaml`**
```yaml
sources:
  - name: "mydb"
    type: "SqlServer"
    connectionString: "${SQL_CONNECTION_STRING}"

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    authMethod: "ServicePrincipal"
    storageAccountUrl: "${STORAGE_ACCOUNT_URL}"
    tenantId: "${AZURE_TENANT_ID}"
    clientId: "${AZURE_CLIENT_ID}"
    clientSecret: "${AZURE_CLIENT_SECRET}"
    containerName: "exports"

batchSize: 1000

exports:
  - sourceName: "mydb"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "customers.parquet"
    format: "parquet"
```

**Note:** YAML doesn't natively support environment variable expansion. You'll need to:

1. **Pre-process the YAML with a script:**
   ```bash
   # Using envsubst (Linux/Mac)
   envsubst < config-env.yaml > config-processed.yaml
   BlobBridge config-processed.yaml
   ```

2. **Or set values in your deployment tool** (Azure DevOps, GitHub Actions, etc.)

3. **Or use Azure Key Vault references** (when deploying to Azure App Service)

---

## Comparison Matrix

| Method | Secrets in Config | Azure Only | Setup Complexity | Security | Best For |
|--------|-------------------|------------|------------------|----------|----------|
| Connection String | ✅ Yes (Account Key) | ❌ No | ⭐ Low | ⚠️ Low | Dev/Testing |
| Service Principal | ⚠️ Yes (Client Secret) | ❌ No | ⭐⭐ Medium | ✅ High | Production, CI/CD |
| Managed Identity | ❌ No | ✅ Yes | ⭐⭐⭐ High | ✅✅ Highest | Azure VMs/Apps |
| SAS Token | ⚠️ Yes (Token) | ❌ No | ⭐ Low | ⚠️ Medium | Temp Access |

---

## Recommended Approach by Environment

### Development
- **Use:** Connection String or SAS Token
- **Why:** Simple setup, easy to share in team

### CI/CD Pipeline
- **Use:** Service Principal
- **Why:** Works from anywhere, supports secret rotation

### Production (Azure-hosted)
- **Use:** Managed Identity (System-assigned)
- **Why:** No secrets, automatic credential management

### Production (On-premises/External)
- **Use:** Service Principal with Azure Key Vault
- **Why:** Secure secret storage, supports rotation

---

## Next Steps

1. Choose authentication method based on your environment
2. Follow prerequisites section for setup
3. Create configuration file
4. Test with small dataset
5. Deploy to production

📘 See [AUTHENTICATION.md](AUTHENTICATION.md) for detailed setup instructions and troubleshooting.

