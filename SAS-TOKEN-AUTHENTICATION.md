# SAS Token Authentication for Azure Storage

BlobBridge supports **Shared Access Signature (SAS)** tokens as an authentication method for Azure Blob Storage and Azure Data Lake Storage Gen2. SAS tokens provide delegated, time-limited access to storage resources without exposing account keys.

## When to Use SAS Token Authentication

### ✅ Use SAS Tokens When:

- **Time-Limited Access**: Need temporary access that expires automatically
- **Granular Permissions**: Control exactly what operations are allowed (read, write, delete, list)
- **Delegated Access**: Share access without sharing account keys
- **Third-Party Integration**: Provide controlled access to external services
- **Audit Trail**: Track who generated which SAS tokens
- **Least Privilege**: Limit access to specific containers/filesystems
- **Credential Rotation**: Easier to revoke by regenerating SAS token

### ⚠️ Use Other Methods When:

- **Long-Term Production**: Use **Managed Identity** for Azure-hosted applications
- **CI/CD Pipelines**: Use **Service Principal** for automation
- **Development**: Use **Connection String** for simplicity

---

## SAS Token vs Other Authentication Methods

| Feature | Connection String | SAS Token | Service Principal | Managed Identity |
|---------|------------------|-----------|-------------------|------------------|
| **Secrets Required** | ✅ Account Key | ⚠️ SAS Token | ⚠️ Client Secret | ❌ None |
| **Time-Limited** | ❌ Permanent | ✅ Expires | ❌ Permanent | ❌ Permanent |
| **Granular Permissions** | ❌ Full Access | ✅ Customizable | ✅ RBAC | ✅ RBAC |
| **Azure Only** | ❌ | ❌ | ❌ | ✅ |
| **Revocable** | ⚠️ Regenerate Key | ✅ Regenerate SAS | ✅ Delete SP | ✅ Remove Role |
| **Best For** | Development | Temporary/External | Production CI/CD | Azure VMs/Apps |

---

## Configuration

### Basic SAS Token Configuration

```yaml
destinations:
  - name: "blob-storage-sas"
    type: "AzureBlobStorage"
    authMethod: "SasToken"
    storageAccountUrl: "https://mystorageaccount.blob.core.windows.net"
    sasToken: "?sv=2021-06-08&ss=b&srt=sco&sp=rwdlac&se=2024-12-31T23:59:59Z&st=2024-01-01T00:00:00Z&spr=https&sig=..."
    containerName: "exports"
```

### Data Lake with SAS Token

```yaml
destinations:
  - name: "data-lake-sas"
    type: "AzureDataLake"
    authMethod: "SasToken"
    storageAccountUrl: "https://mydatalake.blob.core.windows.net"  # or .dfs.core.windows.net
    sasToken: "?sv=2021-06-08&ss=bfqt&srt=sco&sp=rwdlacup&se=2024-12-31T23:59:59Z&st=2024-01-01T00:00:00Z&spr=https&sig=..."
    fileSystemName: "datalake"
```

### Key Points

1. **storageAccountUrl**: Storage account endpoint URL
   - Blob Storage: `https://<account>.blob.core.windows.net`
   - Data Lake: `https://<account>.blob.core.windows.net` or `.dfs.core.windows.net`

2. **sasToken**: The SAS token string
   - Can include or omit the leading `?`
   - BlobBridge handles both formats automatically

---

## Generating SAS Tokens

### Azure Portal (Easy)

1. Navigate to your storage account in Azure Portal
2. Go to **Security + networking** → **Shared access signature**
3. Configure SAS token parameters:
   - **Allowed services**: Blob, File, Queue, Table
   - **Allowed resource types**: Service, Container, Object
   - **Allowed permissions**: Read, Write, Delete, List, Add, Create, Update, Process
   - **Start and expiry date/time**: Set validity period
   - **Allowed protocols**: HTTPS only (recommended)
4. Click **Generate SAS and connection string**
5. Copy the **SAS token** (starts with `?sv=...`)

### Azure CLI

**Account-level SAS:**
```bash
# Generate SAS token for blob service
az storage account generate-sas \
  --account-name mystorageaccount \
  --services b \
  --resource-types sco \
  --permissions rwdlac \
  --expiry 2024-12-31T23:59:59Z \
  --start 2024-01-01T00:00:00Z \
  --https-only \
  --output tsv
```

**Container-level SAS:**
```bash
# Get account key first
ACCOUNT_KEY=$(az storage account keys list \
  --account-name mystorageaccount \
  --query '[0].value' -o tsv)

# Generate container SAS
az storage container generate-sas \
  --account-name mystorageaccount \
  --account-key $ACCOUNT_KEY \
  --name exports \
  --permissions rwdl \
  --expiry 2024-12-31T23:59:59Z \
  --start 2024-01-01T00:00:00Z \
  --https-only \
  --output tsv
```

### PowerShell

```powershell
# Get storage account context
$context = New-AzStorageContext -StorageAccountName "mystorageaccount" -UseConnectedAccount

# Generate account SAS
$sasToken = New-AzStorageAccountSASToken `
    -Context $context `
    -Service Blob `
    -ResourceType Service,Container,Object `
    -Permission "rwdlac" `
    -StartTime (Get-Date) `
    -ExpiryTime (Get-Date).AddYears(1) `
    -Protocol HttpsOnly

Write-Output $sasToken
```

---

## SAS Token Parameters Explained

A SAS token looks like:
```
?sv=2021-06-08&ss=b&srt=sco&sp=rwdlac&se=2024-12-31T23:59:59Z&st=2024-01-01T00:00:00Z&spr=https&sig=Base64Signature
```

| Parameter | Description | Example Values |
|-----------|-------------|----------------|
| `sv` | Storage version | `2021-06-08` (API version) |
| `ss` | Services | `b` (blob), `f` (file), `q` (queue), `t` (table) |
| `srt` | Resource types | `s` (service), `c` (container), `o` (object) |
| `sp` | Permissions | `r` (read), `w` (write), `d` (delete), `l` (list), `a` (add), `c` (create), `u` (update), `p` (process) |
| `se` | Expiry time | `2024-12-31T23:59:59Z` (UTC) |
| `st` | Start time | `2024-01-01T00:00:00Z` (UTC) |
| `spr` | Protocol | `https` or `https,http` |
| `sig` | Signature | Base64-encoded signature |

---

## Permissions Required for BlobBridge

### Minimum Permissions for Blob Storage

- **Read** (`r`): List and download blobs
- **Write** (`w`): Upload blobs
- **Create** (`c`): Create new blobs
- **List** (`l`): List containers

**Recommended**: `rwdlac` (read, write, delete, list, add, create)

```bash
--permissions rwdlac
```

### Minimum Permissions for Data Lake

- **Read** (`r`): Read files
- **Write** (`w`): Write files  
- **Create** (`c`): Create files
- **Update** (`u`): Modify files
- **List** (`l`): List filesystem

**Recommended**: `rwdlacu` (read, write, delete, list, add, create, update)

```bash
--permissions rwdlacu
```

---

## Examples

### Example 1: Temporary Export Access

Generate 24-hour SAS token for one-time export:

```bash
# Generate 24-hour SAS token
az storage account generate-sas \
  --account-name mystorageaccount \
  --services b \
  --resource-types sco \
  --permissions rwc \
  --expiry $(date -u -d "+1 day" '+%Y-%m-%dT%H:%M:%SZ') \
  --start $(date -u '+%Y-%m-%dT%H:%M:%SZ') \
  --https-only \
  --output tsv
```

**Configuration:**
```yaml
destinations:
  - name: "temp-export"
    type: "AzureBlobStorage"
    authMethod: "SasToken"
    storageAccountUrl: "https://mystorageaccount.blob.core.windows.net"
    sasToken: "sv=2021-06-08&ss=b&srt=sco&sp=rwc&se=2024-01-16T12:00:00Z&st=2024-01-15T12:00:00Z&spr=https&sig=..."
    containerName: "temp-exports"

exports:
  - sourceName: "production-db"
    tableName: "Orders"
    destinationName: "temp-export"
    outputName: "orders/export-{{ utcNow.timestamp }}.parquet"
    format: "parquet"
```

### Example 2: Read-Only Access for Analysis

SAS token with read-only permissions:

```bash
az storage container generate-sas \
  --account-name mystorageaccount \
  --name exports \
  --permissions rl \
  --expiry 2024-12-31T23:59:59Z \
  --https-only \
  --output tsv
```

### Example 3: Container-Specific SAS

Limit access to specific container:

```yaml
destinations:
  - name: "sales-export"
    type: "AzureBlobStorage"
    authMethod: "SasToken"
    storageAccountUrl: "https://mystorageaccount.blob.core.windows.net"
    sasToken: "?sv=2021-06-08&sr=c&si=sales-policy&sig=..."  # Container-scoped SAS
    containerName: "sales-data"
```

### Example 4: Environment Variables for Security

Keep SAS tokens out of configuration files:

**config.yaml:**
```yaml
destinations:
  - name: "secure-export"
    type: "AzureDataLake"
    authMethod: "SasToken"
    storageAccountUrl: "https://mydatalake.dfs.core.windows.net"
    sasToken: "${AZURE_SAS_TOKEN}"  # Reference environment variable
    fileSystemName: "exports"
```

**Shell:**
```bash
export AZURE_SAS_TOKEN="?sv=2021-06-08&ss=bfqt&srt=sco&sp=rwdlacup&se=2024-12-31T23:59:59Z&sig=..."
blobbridge config.yaml
```

---

## Security Best Practices

### 1. Use HTTPS Only

Always set `--https-only` when generating SAS tokens:

```bash
az storage account generate-sas \
  --https-only \
  ...
```

### 2. Set Expiration Times

Use short-lived SAS tokens (hours/days, not years):

```bash
# Good: 1 day
--expiry $(date -u -d "+1 day" '+%Y-%m-%dT%H:%M:%SZ')

# Bad: 10 years
--expiry 2034-12-31T23:59:59Z
```

### 3. Least Privilege

Grant only required permissions:

```bash
# Export only: read + write + create
--permissions rwc

# Full access (avoid unless needed)
--permissions rwdlacup
```

### 4. Store Securely

- ❌ Don't commit SAS tokens to source control
- ✅ Use environment variables
- ✅ Use Azure Key Vault
- ✅ Use secret management systems

### 5. Monitor Usage

- Enable Azure Storage Analytics logging
- Monitor for unauthorized access
- Set up alerts for suspicious activity

### 6. Rotate Regularly

```bash
# Script to rotate SAS token monthly
#!/bin/bash
NEW_SAS=$(az storage account generate-sas \
  --account-name mystorageaccount \
  --services b \
  --resource-types sco \
  --permissions rwc \
  --expiry $(date -u -d "+30 days" '+%Y-%m-%dT%H:%M:%SZ') \
  --https-only \
  --output tsv)

# Update configuration or environment variable
echo "export AZURE_SAS_TOKEN='$NEW_SAS'" > sas-token.env
```

---

## Troubleshooting

### Error: "Server failed to authenticate the request"

**Cause**: SAS token expired or invalid

**Solution**:
1. Check expiry time in SAS token (parameter `se`)
2. Verify start time hasn't passed (parameter `st`)
3. Regenerate SAS token

### Error: "This request is not authorized"

**Cause**: Insufficient permissions

**Solution**:
1. Check SAS token permissions (parameter `sp`)
2. Ensure permissions include required operations:
   - Upload requires: `w`, `c`
   - List requires: `l`
3. Regenerate with correct permissions

### Error: "The specified resource does not exist"

**Cause**: Container/filesystem doesn't exist or not accessible

**Solution**:
1. Verify container name in configuration
2. Ensure SAS token has container-level access (`srt` includes `c`)
3. Check if container exists in storage account

### SAS Token Contains Leading `?`

**Not an issue!** BlobBridge handles both formats:

```yaml
# Both work:
sasToken: "?sv=2021-06-08&ss=b..."
sasToken: "sv=2021-06-08&ss=b..."
```

---

## Comparison: Connection String vs SAS Token

### Connection String
```yaml
destinations:
  - name: "storage"
    authMethod: "ConnectionString"
    connectionString: "DefaultEndpointsProtocol=https;AccountName=myaccount;AccountKey=xxxxx;EndpointSuffix=core.windows.net"
    containerName: "exports"
```

**Pros:**
- Simple configuration
- No expiration
- Full access to account

**Cons:**
- Full access (security risk)
- Permanent (can't expire)
- Harder to rotate

### SAS Token
```yaml
destinations:
  - name: "storage"
    authMethod: "SasToken"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    sasToken: "?sv=2021-06-08&ss=b&srt=sco&sp=rwc&se=2024-12-31T23:59:59Z&sig=..."
    containerName: "exports"
```

**Pros:**
- Time-limited access
- Granular permissions
- Revocable
- Delegated access

**Cons:**
- Expires (must regenerate)
- More complex setup
- Requires URL + token

---

## Complete Example

**config.yaml:**
```yaml
sources:
  - name: "production-db"
    type: "SqlServer"
    connectionString: "Server=myserver;Database=ProductionDB;..."

destinations:
  # Blob Storage with SAS
  - name: "blob-sas"
    type: "AzureBlobStorage"
    authMethod: "SasToken"
    storageAccountUrl: "https://mystorageaccount.blob.core.windows.net"
    sasToken: "?sv=2021-06-08&ss=b&srt=sco&sp=rwdlac&se=2024-12-31T23:59:59Z&st=2024-01-01T00:00:00Z&spr=https&sig=YOUR_SIGNATURE_HERE"
    containerName: "exports"

  # Data Lake with SAS
  - name: "datalake-sas"
    type: "AzureDataLake"
    authMethod: "SasToken"
    storageAccountUrl: "https://mydatalake.dfs.core.windows.net"
    sasToken: "?sv=2021-06-08&ss=bfqt&srt=sco&sp=rwdlacup&se=2024-12-31T23:59:59Z&st=2024-01-01T00:00:00Z&spr=https&sig=YOUR_SIGNATURE_HERE"
    fileSystemName: "datalake"

exports:
  - sourceName: "production-db"
    query: "SELECT * FROM Orders WHERE OrderDate >= DATEADD(day, -7, GETDATE())"
    destinationName: "blob-sas"
    outputName: "orders/weekly/orders-{{ utcNow.yearMonthDay }}.parquet"
    format: "parquet"

  - sourceName: "production-db"
    tableName: "Customers"
    destinationName: "datalake-sas"
    outputName: "customers/customers-{{ utcNow.timestamp }}.json"
    format: "json"
```

**Generate SAS and run:**
```bash
# 1. Generate SAS token (30 days)
SAS_TOKEN=$(az storage account generate-sas \
  --account-name mystorageaccount \
  --services b \
  --resource-types sco \
  --permissions rwdlac \
  --expiry $(date -u -d "+30 days" '+%Y-%m-%dT%H:%M:%SZ') \
  --https-only \
  --output tsv)

# 2. Update configuration or use environment variable
export AZURE_SAS_TOKEN="$SAS_TOKEN"

# 3. Run BlobBridge
blobbridge config.yaml
```

---

## See Also

- [Azure Storage SAS Documentation](https://docs.microsoft.com/azure/storage/common/storage-sas-overview)
- [AUTHENTICATION.md](AUTHENTICATION.md) - All authentication methods
- [QUICKSTART-AUTH.md](QUICKSTART-AUTH.md) - Quick authentication examples
