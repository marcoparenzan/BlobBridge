# Azure Data Lake Storage Gen2 Support

BlobBridge fully supports Azure Data Lake Storage Gen2 (ADLS Gen2) as a destination for your data exports. Data Lake Storage Gen2 combines the capabilities of Azure Data Lake Storage Gen1 with Azure Blob Storage, providing a hierarchical namespace optimized for big data analytics workloads.

## When to Use Azure Data Lake Storage Gen2

### ✅ Use Data Lake Storage Gen2 When:

- **Big Data Analytics**: Processing large datasets with Apache Spark, Databricks, or Azure Synapse Analytics
- **Data Lakes**: Building bronze/silver/gold medallion architectures
- **Machine Learning**: Storing training datasets and ML pipelines
- **Hierarchical Organization**: Need directory-like structure with path operations
- **High-Performance Analytics**: Require optimized performance for analytics workloads
- **Delta Lake/Iceberg**: Using modern lakehouse table formats

### ⚠️ Use Blob Storage When:

- **Simple Object Storage**: Basic file storage without hierarchical needs
- **General Purpose**: Mixed workloads (web content, backups, media)
- **Legacy Applications**: Existing applications built for blob storage
- **Cost Optimization**: Lower storage costs for infrequently accessed data

---

## Key Differences: Data Lake vs Blob Storage

| Feature | Azure Blob Storage | Azure Data Lake Gen2 |
|---------|-------------------|---------------------|
| **Namespace** | Flat (containers + blobs) | Hierarchical (filesystems + directories) |
| **Use Case** | General object storage | Big data analytics |
| **Performance** | Standard | Optimized for analytics |
| **Directory Operations** | Limited | Native support |
| **Pricing** | Standard blob pricing | Same as blob + HNS feature |
| **Analytics Tools** | Limited integration | Native Spark/Databricks/Synapse |
| **Access Control** | Container/blob level | File/directory level (ACLs) |

---

## Configuration

### Destination Type

Use `type: "AzureDataLake"` or `type: "AzureDataLakeStorage"` for Data Lake destinations:

```yaml
destinations:
  - name: "my-datalake"
    type: "AzureDataLake"  # or "AzureDataLakeStorage"
    # ... authentication configuration
    fileSystemName: "analytics"  # Use fileSystemName instead of containerName
```

### Key Configuration Differences

**Azure Blob Storage:**
```yaml
destinations:
  - name: "blob-storage"
    type: "AzureBlobStorage"
    containerName: "exports"  # ← Container name
```

**Azure Data Lake Storage Gen2:**
```yaml
destinations:
  - name: "data-lake"
    type: "AzureDataLake"
    fileSystemName: "analytics"  # ← File system name (equivalent to container)
```

---

## Authentication Methods

Data Lake Storage Gen2 supports **all the same authentication methods** as Blob Storage:

### 1. Connection String

```yaml
destinations:
  - name: "datalake-dev"
    type: "AzureDataLake"
    authMethod: "ConnectionString"
    connectionString: "DefaultEndpointsProtocol=https;AccountName=myaccount;AccountKey=mykey;EndpointSuffix=core.windows.net"
    fileSystemName: "raw-data"
```

### 2. Service Principal (Recommended for Production)

```yaml
destinations:
  - name: "datalake-prod"
    type: "AzureDataLake"
    authMethod: "ServicePrincipal"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"  # Auto-converts to .dfs endpoint
    tenantId: "00000000-0000-0000-0000-000000000000"
    clientId: "11111111-1111-1111-1111-111111111111"
    clientSecret: "your-client-secret"
    fileSystemName: "production"
```

**Required Azure Permissions:**
```bash
# Grant Storage Blob Data Contributor role
az role assignment create \
  --assignee {service-principal-id} \
  --role "Storage Blob Data Contributor" \
  --scope /subscriptions/{subscription}/resourceGroups/{rg}/providers/Microsoft.Storage/storageAccounts/{account}
```

### 3. Managed Identity (Best for Azure)

**System-Assigned:**
```yaml
destinations:
  - name: "datalake-mi"
    type: "AzureDataLake"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    fileSystemName: "curated"
```

**User-Assigned:**
```yaml
destinations:
  - name: "datalake-mi-user"
    type: "AzureDataLake"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    clientId: "22222222-2222-2222-2222-222222222222"
    fileSystemName: "curated"
```

### 4. SAS Token

```yaml
destinations:
  - name: "datalake-sas"
    type: "AzureDataLake"
    authMethod: "SasToken"
    storageAccountUrl: "https://myaccount.blob.core.windows.net"
    sasToken: "sv=2023-01-03&ss=bfqt&srt=sco&sp=rwdlacupitfx&se=2024-12-31..."
    fileSystemName: "shared"
```

---

## Identity-Based Pattern (Recommended)

Use centralized identity management for credential reuse:

```yaml
identities:
  - name: "prod-datalake-sp"
    type: "ServicePrincipal"
    tenantId: "00000000-0000-0000-0000-000000000000"
    clientId: "11111111-1111-1111-1111-111111111111"
    clientSecret: "your-secret"

destinations:
  # Bronze layer (raw data)
  - name: "bronze"
    type: "AzureDataLake"
    authMethod: "Identity"
    identityName: "prod-datalake-sp"  # Reuse credentials
    storageAccountUrl: "https://prodlake.blob.core.windows.net"
    fileSystemName: "bronze"

  # Silver layer (cleaned data)
  - name: "silver"
    type: "AzureDataLake"
    authMethod: "Identity"
    identityName: "prod-datalake-sp"  # Same credentials
    storageAccountUrl: "https://prodlake.blob.core.windows.net"
    fileSystemName: "silver"

  # Gold layer (aggregated data)
  - name: "gold"
    type: "AzureDataLake"
    authMethod: "Identity"
    identityName: "prod-datalake-sp"  # Same credentials
    storageAccountUrl: "https://prodlake.blob.core.windows.net"
    fileSystemName: "gold"
```

---

## Common Data Lake Patterns

### 1. Medallion Architecture (Bronze/Silver/Gold)

```yaml
exports:
  # Bronze: Raw data
  - sourceName: "production-db"
    query: "SELECT * FROM RawEvents WHERE CreatedDate >= '{{ now.YYYY }}-{{ now.MM }}-{{ now.DD }}'"
    destinationName: "bronze"
    outputName: "events/year={{ now.YYYY }}/month={{ now.MM }}/day={{ now.DD }}/events.parquet"
    format: "parquet"

  # Silver: Cleaned and validated data
  - sourceName: "production-db"
    query: |
      SELECT 
        EventID,
        UserID,
        UPPER(EventType) as EventType,
        ValidatedData,
        CreatedDate
      FROM Events
      WHERE IsValid = 1 AND CreatedDate >= '{{ now.YYYY }}-{{ now.MM }}-01'
    destinationName: "silver"
    outputName: "events/year={{ now.YYYY }}/month={{ now.MM }}/cleaned_events.parquet"
    format: "parquet"

  # Gold: Aggregated business metrics
  - sourceName: "reporting-db"
    query: |
      SELECT 
        DATE(EventDate) as Date,
        EventType,
        COUNT(*) as EventCount,
        COUNT(DISTINCT UserID) as UniqueUsers
      FROM Events
      WHERE EventDate >= '{{ now.YYYY }}-{{ now.MM }}-01'
      GROUP BY DATE(EventDate), EventType
    destinationName: "gold"
    outputName: "metrics/year={{ now.YYYY }}/month={{ now.MM }}/event_metrics.parquet"
    format: "parquet"
```

### 2. Hive-Style Partitioning

Organize data with partition keys for efficient querying:

```yaml
exports:
  - sourceName: "production-db"
    query: "SELECT * FROM Sales WHERE SaleDate >= '{{ now.YYYY }}-{{ now.MM }}-01'"
    destinationName: "datalake"
    outputName: "sales/year={{ now.YYYY }}/month={{ now.MM }}/region=US/sales.parquet"
    format: "parquet"
```

**Directory Structure:**
```
/sales/
  /year=2024/
    /month=01/
      /region=US/
        sales.parquet
      /region=EU/
        sales.parquet
    /month=02/
      /region=US/
        sales.parquet
```

### 3. Time-Based Partitioning for IoT/Logs

```yaml
exports:
  - sourceName: "production-db"
    tableName: "DeviceTelemetry"
    destinationName: "datalake"
    outputName: "telemetry/dt={{ now.YYYY }}-{{ now.MM }}-{{ now.DD }}/hour={{ now.HH }}/telemetry.parquet"
    format: "parquet"
```

### 4. Delta Lake Format (with Parquet)

```yaml
exports:
  - sourceName: "production-db"
    query: "SELECT * FROM Transactions WHERE TransactionDate >= '{{ now.YYYY }}-{{ now.MM }}-{{ now.DD }}'"
    destinationName: "datalake"
    outputName: "delta/transactions/_delta_log/{{ now.YYYY }}{{ now.MM }}{{ now.DD }}_{{ now.HH }}{{ now.mm }}_{{ now.ss }}.parquet"
    format: "parquet"
```

---

## URL Conversion

BlobBridge automatically converts Blob URLs to Data Lake (DFS) URLs:

**Input (Blob URL):**
```yaml
storageAccountUrl: "https://myaccount.blob.core.windows.net"
```

**Automatic Conversion (DFS URL):**
```
https://myaccount.dfs.core.windows.net
```

This ensures compatibility with Data Lake Gen2's optimized endpoint.

---

## Integration with Analytics Tools

### Azure Synapse Analytics

```sql
-- Access parquet files from Synapse Serverless SQL Pool
SELECT *
FROM OPENROWSET(
    BULK 'https://myaccount.dfs.core.windows.net/analytics/sales/year=2024/month=01/*.parquet',
    FORMAT = 'PARQUET'
) AS data
```

### Databricks

```python
# Read parquet from Data Lake in Databricks
df = spark.read.parquet("abfss://analytics@myaccount.dfs.core.windows.net/sales/year=2024/month=01/")
df.show()
```

### Apache Spark

```python
# Read with PySpark
df = spark.read.format("parquet") \
    .option("header", "true") \
    .load("abfss://analytics@myaccount.dfs.core.windows.net/sales/year=2024/")
```

### Azure Data Factory

Use Data Lake as source/sink in ADF pipelines with native integration.

---

## Performance Optimization

### 1. Use Parquet Format

Parquet is optimized for analytics workloads:

```yaml
exports:
  - sourceName: "production-db"
    query: "SELECT * FROM LargeTable"
    destinationName: "datalake"
    outputName: "data/large_table.parquet"
    format: "parquet"  # Columnar storage, compression, predicate pushdown
```

### 2. Partition Large Datasets

Split data into partitions for parallel processing:

```yaml
exports:
  - sourceName: "production-db"
    query: "SELECT * FROM Events WHERE Year = {{ now.YYYY }} AND Month = {{ now.MM }}"
    destinationName: "datalake"
    outputName: "events/year={{ now.YYYY }}/month={{ now.MM }}/events.parquet"
    format: "parquet"
```

### 3. Use Hierarchical Paths

Organize with meaningful directory structure:

```
/bronze/source_system/domain/year=2024/month=01/
/silver/domain/year=2024/month=01/
/gold/business_area/metrics/year=2024/
```

---

## Security Best Practices

### 1. Use Managed Identity

Eliminate secrets entirely for Azure-hosted workloads:

```yaml
destinations:
  - name: "secure-lake"
    type: "AzureDataLake"
    authMethod: "ManagedIdentity"  # No credentials needed
    storageAccountUrl: "https://prodlake.blob.core.windows.net"
    fileSystemName: "secure-data"
```

### 2. Enable Azure Private Link

Restrict access to Data Lake via private endpoints.

### 3. Use Azure RBAC

Assign fine-grained permissions:

```bash
# Storage Blob Data Contributor (read/write)
az role assignment create \
  --assignee {principal-id} \
  --role "Storage Blob Data Contributor" \
  --scope {storage-account-resource-id}

# Storage Blob Data Reader (read-only)
az role assignment create \
  --assignee {principal-id} \
  --role "Storage Blob Data Reader" \
  --scope {storage-account-resource-id}
```

### 4. Enable Soft Delete

Protect against accidental deletion:

```bash
az storage account blob-service-properties update \
  --account-name myaccount \
  --enable-delete-retention true \
  --delete-retention-days 30
```

---

## Troubleshooting

### "The specified filesystem does not exist"

**Cause:** Filesystem (container) not created.

**Solution:** BlobBridge automatically creates filesystems. Ensure the identity has **Storage Blob Data Contributor** role.

### "This request is not authorized"

**Cause:** Missing RBAC permissions.

**Solution:**
```bash
# Verify role assignment
az role assignment list --assignee {principal-id} --scope {storage-account-scope}

# Add required role
az role assignment create \
  --assignee {principal-id} \
  --role "Storage Blob Data Contributor" \
  --scope {storage-account-scope}
```

### "Cannot access blob.core.windows.net endpoint"

**Cause:** Using wrong endpoint for Data Lake.

**Solution:** BlobBridge automatically converts `.blob.` to `.dfs.` URLs. Verify `storageAccountUrl` is set correctly.

---

## Cost Optimization

### 1. Use Access Tiers

Archive infrequently accessed data:

```bash
# Set default access tier for filesystem
az storage fs directory metadata update \
  --file-system analytics \
  --path archived/ \
  --metadata tier=Archive
```

### 2. Enable Lifecycle Management

Automatically transition data to cool/archive tiers:

```bash
az storage account management-policy create \
  --account-name myaccount \
  --policy @lifecycle-policy.json
```

### 3. Monitor Storage Costs

Use Azure Cost Management to track Data Lake expenses.

---

## References

- [Azure Data Lake Storage Gen2 Documentation](https://docs.microsoft.com/en-us/azure/storage/blobs/data-lake-storage-introduction)
- [Best Practices for Data Lake Storage Gen2](https://docs.microsoft.com/en-us/azure/storage/blobs/data-lake-storage-best-practices)
- [Azure Storage SDKs](https://docs.microsoft.com/en-us/azure/storage/common/storage-sdks)
- [BlobBridge Authentication Guide](AUTHENTICATION.md)
- [BlobBridge Identity Pattern Guide](IDENTITY-PATTERN.md)

