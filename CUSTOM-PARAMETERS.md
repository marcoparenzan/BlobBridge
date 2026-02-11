# Custom Parameters

BlobBridge supports custom parameters that can be defined in the YAML configuration file and/or passed from the command line. Parameters can be used in templates throughout your configuration (queries, outputNames, table names, etc.).

## Defining Parameters

### In YAML Configuration

Define default parameters in your configuration file:

```yaml
parameters:
  environment: "dev"
  region: "us-east-1"
  year: "2024"

sources:
  - name: "production-db"
    type: "SqlServer"
    connectionString: "Server=myserver;Database=mydb;..."

# ... rest of configuration
```

### From Command Line

Override or add parameters using the `--param` (or `-p`) option:

```bash
blobbridge config.yaml --param environment=production --param region=eu-west-1
```

**Command line parameters override YAML parameters** - This allows you to:
- Define defaults in YAML
- Override them at runtime
- Use the same config file for different environments

### Priority Order

1. **Command Line** (highest priority)
2. **YAML Configuration** (default values)

**Example:**
```yaml
# config.yaml
parameters:
  environment: "dev"
  region: "us-east-1"
  year: "2024"
```

```bash
# Override environment and region, keep year from YAML
blobbridge config.yaml --param environment=prod --param region=eu-west-1

# Final parameters:
# - environment: "prod" (from CLI)
# - region: "eu-west-1" (from CLI)  
# - year: "2024" (from YAML)
```

## Accessing Parameters in Templates

Custom parameters are available in all Scriban templates through the `parameters` object:

### In Queries

```yaml
exports:
  - sourceName: "production-db"
    query: |
      SELECT * FROM Orders
      WHERE OrderDate >= '{{ parameters.startDate }}'
        AND Region = '{{ parameters.region }}'
    destinationName: "my-storage"
    outputName: "exports/orders-{{ parameters.region }}.parquet"
    format: "parquet"
```

### In Output Names

```yaml
exports:
  - sourceName: "reporting-db"
    tableName: "Sales"
    destinationName: "my-blob"
    outputName: "data/{{ parameters.environment }}/{{ parameters.year }}/sales-{{ utcNow.year }}-{{ utcNow.month }}.json"
    format: "json"
```

### In Table Names

```yaml
exports:
  - sourceName: "analytics-db"
    tableName: "Metrics_{{ parameters.region }}_{{ parameters.year }}"
    destinationName: "data-lake"
    outputName: "metrics/{{ parameters.region }}/data.parquet"
    format: "parquet"
```

### In Event Hub/Service Bus Properties

```yaml
exports:
  - sourceName: "production-db"
    query: "SELECT * FROM Events"
    destinationName: "eventhub-prod"
    outputName: "env={{ parameters.environment }},region={{ parameters.region }},version={{ parameters.version }}"
    format: "json"
```

## Complete Examples

### Example 1: YAML Defaults with CLI Override

**config.yaml:**
```yaml
# Define default parameters
parameters:
  environment: "dev"
  region: "us-east-1"
  year: "2024"
  status: "completed"

sources:
  - name: "production-db"
    type: "SqlServer"
    connectionString: "Server=myserver;Database=mydb;..."

destinations:
  - name: "data-lake"
    type: "AzureDataLake"
    authMethod: "Identity"
    identityName: "prod-identity"
    storageAccountUrl: "https://mystorage.dfs.core.windows.net"
    fileSystemName: "exports"

identities:
  - name: "prod-identity"
    type: "ManagedIdentity"

exports:
  - sourceName: "production-db"
    query: |
      SELECT 
        OrderId,
        CustomerId,
        OrderAmount,
        OrderDate
      FROM Orders
      WHERE OrderDate >= DATEADD(year, -1, GETDATE())
        AND Region = '{{ parameters.region }}'
        AND Status = '{{ parameters.status }}'
    destinationName: "data-lake"
    outputName: "orders/{{ parameters.environment }}/{{ parameters.region }}/{{ parameters.year }}/orders-{{ utcNow.date }}.parquet"
    format: "parquet"
    description: "Export orders for {{ parameters.environment }}"
```

**Command line (use defaults):**
```bash
# Uses: environment=dev, region=us-east-1, year=2024, status=completed
blobbridge config.yaml
```

**Command line (override for production):**
```bash
# Uses: environment=production, region=eu-west-1, year=2024, status=completed
blobbridge config.yaml \
  --param environment=production \
  --param region=eu-west-1
```

**Result:**
- YAML defaults provide base configuration
- CLI parameters override specific values
- Same config file works for all environments

### Example 2: Date Range Parameters

**config.yaml:**
```yaml
parameters:
  # Defaults for current month
  startDate: "2024-01-01"
  endDate: "2024-01-31"
  environment: "dev"

exports:
  - sourceName: "production-db"
    query: |
      SELECT * FROM Sales
      WHERE SaleDate BETWEEN '{{ parameters.startDate }}' AND '{{ parameters.endDate }}'
    destinationName: "storage"
    outputName: "sales/{{ parameters.environment }}/{{ parameters.startDate }}_to_{{ parameters.endDate }}.parquet"
    format: "parquet"
```

**Command line (custom date range):**
```bash
blobbridge config.yaml \
  --param startDate=2024-03-01 \
  --param endDate=2024-03-31 \
  --param environment=production
```

## Use Cases

### 1. Multi-Environment Deployments (YAML Defaults + CLI Override)

**Best Practice:** Define environment-agnostic defaults in YAML, override environment-specific values via CLI.

**config.yaml:**
```yaml
parameters:
  # Common defaults
  environment: "dev"
  batchSize: "1000"
  retentionDays: "30"

exports:
  - sourceName: "db"
    tableName: "Orders"
    destinationName: "storage"
    outputName: "{{ parameters.environment }}/orders.parquet"
    format: "parquet"
```

**Usage:**
```bash
# Development (uses YAML defaults)
blobbridge config.yaml

# Staging (override environment)
blobbridge config.yaml --param environment=staging

# Production (override environment and batch size)
blobbridge config.yaml \
  --param environment=production \
  --param batchSize=5000 \
  --param retentionDays=90
```

### 2. Date-Based Partitioning with Smart Defaults

**config.yaml:**
```yaml
parameters:
  # Default to current month
  year: "2024"
  month: "01"

exports:
  - sourceName: "analytics-db"
    query: |
      SELECT * FROM Metrics
      WHERE YEAR(MetricDate) = {{ parameters.year }}
        AND MONTH(MetricDate) = {{ parameters.month }}
    destinationName: "data-lake"
    outputName: "metrics/year={{ parameters.year }}/month={{ parameters.month }}/data.parquet"
    format: "parquet"
```

**Usage:**
```bash
# Current month (uses YAML defaults)
blobbridge config.yaml

# Specific month (override)
blobbridge config.yaml --param month=03

# Different year and month
blobbridge config.yaml --param year=2023 --param month=12
```

### 3. Regional Exports with Fallbacks

```bash
blobbridge config.yaml --param region=us-east-1 --param datacenter=dc1
```

```yaml
exports:
  - sourceName: "regional-db"
    query: |
      SELECT * FROM Customers
      WHERE Region = '{{ parameters.region }}'
    destinationName: "eventhub"
    outputName: "region={{ parameters.region }},datacenter={{ parameters.datacenter }}"
    format: "json"
```

### 4. CI/CD Pipeline Integration

**Azure DevOps Pipeline:**
```yaml
steps:
- script: |
    blobbridge config.yaml \
      --param buildId=$(Build.BuildId) \
      --param environment=$(Environment) \
      --param branch=$(Build.SourceBranch) \
      --param timestamp=$(date +%s)
  displayName: 'Export database data'
```

**GitHub Actions:**
```yaml
- name: Export data
  run: |
    blobbridge config.yaml \
      --param workflow=${{ github.workflow }} \
      --param runId=${{ github.run_id }} \
      --param environment=${{ github.event.inputs.environment }} \
      --param commitSha=${{ github.sha }}
```

### 5. Dynamic Table Selection

```bash
blobbridge config.yaml --param tablePrefix=Sales --param year=2024
```

```yaml
exports:
  - sourceName: "warehouse-db"
    tableName: "{{ parameters.tablePrefix }}_{{ parameters.year }}"
    destinationName: "storage"
    outputName: "tables/{{ parameters.tablePrefix }}/{{ parameters.year }}/data.parquet"
    format: "parquet"
```

## Available Template Variables

In addition to custom parameters, you can use these built-in variables:

### Date/Time
- `{{ now.year }}` - Current year (local time)
- `{{ now.month }}` - Current month (local time)
- `{{ now.day }}` - Current day (local time)
- `{{ now.hour }}` - Current hour (local time)
- `{{ now.date }}` - Current date as YYYY-MM-DD (local time)
- `{{ now.unixTimestamp }}` - Unix timestamp (local time)

- `{{ utcNow.year }}` - Current year (UTC)
- `{{ utcNow.month }}` - Current month (UTC)
- `{{ utcNow.day }}` - Current day (UTC)
- `{{ utcNow.hour }}` - Current hour (UTC)
- `{{ utcNow.date }}` - Current date as YYYY-MM-DD (UTC)
- `{{ utcNow.unixTimestamp }}` - Unix timestamp (UTC)

### Export Context
- `{{ export.query }}` - The SQL query being executed
- `{{ export.tableName }}` - The table name (if specified)
- `{{ export.format }}` - Export format (parquet/json/yaml)
- `{{ export.description }}` - Export description

### Source Context
- `{{ source.name }}` - Source database name
- `{{ source.type }}` - Source type (SqlServer/PostgreSql)

### Destination Context
- `{{ destination.name }}` - Destination name
- `{{ destination.type }}` - Destination type (AzureBlobStorage/EventHub/etc.)
- `{{ destination.containerName }}` - Container/FileSystem name

### Custom Parameters
- `{{ parameters.yourCustomKey }}` - Your custom parameter value

## Best Practices

1. **Use consistent naming**: Use lowercase with underscores or camelCase for parameter names
   ```bash
   --param environment=prod --param start_date=2024-01-01
   ```

2. **Validate parameters**: Ensure required parameters are provided before running
   ```bash
   if [ -z "$ENV" ]; then echo "Environment required"; exit 1; fi
   blobbridge config.yaml --param environment=$ENV
   ```

3. **Document parameters**: Add comments in your config file
   ```yaml
   # Required parameters:
   # - environment: deployment environment (dev/staging/prod)
   # - year: year for partitioning (YYYY)
   # - region: AWS/Azure region
   ```

4. **Use environment variables in scripts**:
   ```bash
   #!/bin/bash
   ENVIRONMENT=${1:-dev}
   YEAR=$(date +%Y)
   MONTH=$(date +%m)
   
   blobbridge config.yaml \
     --param environment=$ENVIRONMENT \
     --param year=$YEAR \
     --param month=$MONTH
   ```

5. **Combine with built-in variables**:
   ```yaml
   outputName: "data/{{ parameters.environment }}/{{ parameters.region }}/export-{{ utcNow.date }}.parquet"
   ```

## Error Handling

If a parameter is referenced but not provided, the template will render as an empty string:

```yaml
# If --param environment is NOT provided:
outputName: "data/{{ parameters.environment }}/orders.parquet"
# Results in: "data//orders.parquet"
```

To provide default values, use Scriban's coalesce operator:

```yaml
outputName: "data/{{ parameters.environment ?? 'dev' }}/orders.parquet"
# If environment not provided, uses 'dev'
```

## Command Line Help

View parameter help:
```bash
blobbridge --help
```

Output:
```
USAGE:
    blobbridge <CONFIG_FILE> [OPTIONS]

ARGUMENTS:
    <CONFIG_FILE>    Path to YAML configuration file

OPTIONS:
    -p, --param <PARAMETERS>    Custom parameters in key=value format (can be specified multiple times)
    -h, --help                  Prints help information
```
