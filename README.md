# BlobBridge

[![Build and Release](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml)
[![CI Build](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml)

Export data from multiple database sources to Azure Blob Storage, Azure Data Lake Storage Gen2, Azure Event Hubs, Azure Service Bus, and RabbitMQ using a simple CLI tool.

## Features

- 🗄️ **Multiple Sources**: Connect to different SQL Server and PostgreSQL databases
- 📊 **Multiple Exports**: Configure multiple queries/tables in a single YAML file
- 🎯 **Multiple Destinations**: Route exports to different storage accounts, containers, event hubs, service bus, and message brokers
- 🎨 **Multiple Formats**: Support for Parquet, JSON, and YAML output formats (storage destinations)
- 🚀 **Parquet Format**: Efficient columnar storage format with Snappy compression
- 📄 **JSON Format**: Standard JSON format for universal compatibility
- 📝 **YAML Format**: Human-readable YAML format
- ☁️ **Azure Blob Storage**: Direct upload to Azure Blob Storage containers
- 🏞️ **Azure Data Lake Gen2**: Native support for hierarchical namespace and big data analytics
- ⚡ **Azure Event Hubs**: Real-time streaming of database rows as JSON events
- 📨 **Azure Service Bus**: Reliable messaging to queues and topics with advanced routing
- 🐰 **RabbitMQ**: AMQP message broker integration for flexible messaging patterns
- 🔐 **Flexible Authentication**: ConnectionString, Service Principal, Managed Identity, SAS Token (Azure), username/password (RabbitMQ)
- 🔄 **Batch Processing**: Configurable batch size for large datasets (Parquet)
- 📈 **Progress Tracking**: Real-time progress with Spectre.Console UI
- ⚡ **Performance**: Optimized for large datasets with streaming processing
- 🔌 **Template Engine**: Scriban templates for dynamic queries and output paths
- 🎛️ **Custom Parameters**: Pass runtime parameters from command line for flexible configuration

## Supported Database Types

- **SQL Server** - Microsoft SQL Server (all versions supported by Microsoft.Data.SqlClient)
  - Azure SQL Database
  - SQL Server on-premises
  - Azure SQL Managed Instance

- **PostgreSQL** - PostgreSQL databases (all versions supported by Npgsql)
  - Azure Database for PostgreSQL
  - PostgreSQL on-premises
  - Amazon RDS for PostgreSQL
  - Google Cloud SQL for PostgreSQL

  📘 **[See PostgreSQL-specific documentation](POSTGRESQL.md)** for connection strings, data types, and PostgreSQL-specific query examples.

> **Note**: The tool automatically handles data type conversions between different databases and output formats. Common data types (integers, strings, dates, decimals, GUIDs, binary) are fully supported across both SQL Server and PostgreSQL.

## Authentication Methods

BlobBridge supports multiple authentication methods for Azure Blob Storage:

| Method | Secrets Required | Azure Only | Best For |
|--------|------------------|------------|----------|
| **ConnectionString** | ✅ Account Key | ❌ | Development, testing |
| **ServicePrincipal** | ⚠️ Client Secret | ❌ | Production, CI/CD pipelines |
| **ManagedIdentity** | ❌ None | ✅ | Azure VMs, App Services, AKS |
| **SasToken** | ⚠️ SAS Token | ❌ | Time-limited access |

### 🆕 Identity-Based Pattern (Recommended)

Centralize credentials in an `identities` section and reuse across destinations:

```yaml
identities:
  - name: "prod-sp"
    type: "ServicePrincipal"
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."

destinations:
  - name: "storage1"
    authMethod: "Identity"
    identityName: "prod-sp"  # Reuse same credentials
    storageAccountUrl: "https://account1.blob.core.windows.net"
    containerName: "exports"

  - name: "storage2"
    authMethod: "Identity"
    identityName: "prod-sp"  # Reuse again
    storageAccountUrl: "https://account2.blob.core.windows.net"
    containerName: "exports"
```

📘 **[See identity pattern guide](IDENTITY-PATTERN.md)** for centralized credential management  
📘 **[See authentication guide](AUTHENTICATION.md)** for detailed setup instructions  
⚡ **[Quick start examples](QUICKSTART-AUTH.md)** for ready-to-use configurations

## Installation

### Option 1: Download Pre-built Executable (Recommended)

Download the latest release for your platform from the [Releases](https://github.com/marcoparenzan/BlobBridge/releases) page.

Available platforms:
- **Windows** (x64): `BlobBridge.exe`
- **Linux** (x64): `BlobBridge`
- **macOS** (Intel): `BlobBridge`
- **macOS** (Apple Silicon): `BlobBridge`

No .NET installation required - these are self-contained executables.

### Option 2: Build from Source

#### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or later

#### Quick Build
```bash
# Using build script (Linux/macOS)
./build.sh

# Using build script (Windows)
.\build.ps1

# Manual build
dotnet build -c Release
```

For detailed build instructions and cross-platform builds, see [BUILD.md](BUILD.md).

## Configuration

Create a YAML configuration file with your export settings. See `config.example.yaml` for a complete example.

### Basic Configuration

```yaml
# Define data sources
sources:
  - name: "production-db"
    type: "SqlServer"
    connectionString: "Server=prod.database.windows.net;Database=ProdDB;User Id=user;Password=pass;"

  - name: "reporting-db"
    type: "SqlServer"
    connectionString: "Server=reporting.database.windows.net;Database=ReportDB;User Id=user;Password=pass;"

# Define destinations
destinations:
  # Azure Blob Storage
  - name: "production"
    type: "AzureBlobStorage"
    connectionString: "DefaultEndpointsProtocol=https;AccountName=prod;..."
    containerName: "data-exports"

  # Azure Data Lake Storage Gen2
  - name: "datalake"
    type: "AzureDataLake"
    authMethod: "ManagedIdentity"
    storageAccountUrl: "https://mydatalake.blob.core.windows.net"
    fileSystemName: "analytics"

batchSize: 1000

exports:
  - sourceName: "production-db"
    query: "SELECT * FROM Users WHERE Active = 1"
    destinationName: "production"
    outputName: "active-users.parquet"
    format: "parquet"
    description: "Export active users from production"

  - sourceName: "reporting-db"
    tableName: "Orders"
    destinationName: "datalake"
    outputName: "bronze/orders/year={{ now.YYYY }}/month={{ now.MM }}/orders.parquet"
    format: "parquet"
    description: "Export orders to Data Lake bronze layer"
```

### Destination Types

BlobBridge supports four Azure destination types:

| Type | Use Case | Identifier Field | Data Model | Best For |
|------|----------|-----------------|------------|----------|
| **AzureBlobStorage** | General object storage | `containerName` | Files | Simple file storage, backups, general purpose |
| **AzureDataLake** | Big data analytics | `fileSystemName` | Files with hierarchical namespace | Data lakes, Spark/Databricks, ML pipelines |
| **EventHub** | Real-time streaming | `eventHubName` | Events (JSON messages) | Real-time analytics, IoT, CDC, high-throughput streaming |
| **ServiceBus** | Reliable messaging | `queueName` or `topicName` | Messages (JSON with routing) | Command/event processing, workflow orchestration, pub/sub patterns |

📘 **[See Azure Data Lake Gen2 guide](AZURE-DATA-LAKE.md)** for medallion architecture, partitioning strategies, and analytics integration  
📘 **[See Azure Event Hub guide](AZURE-EVENT-HUB.md)** for real-time streaming, event properties, and integration examples  
📘 **[See Azure Service Bus guide](AZURE-SERVICE-BUS.md)** for queue/topic patterns, message properties, and reliable messaging

### Configuration Options

#### Global Settings

- **identities** (optional): Array of reusable identity configurations for authentication
- **sources** (required): Array of database source configurations
- **destinations** (required): Array of destination configurations
- **batchSize** (optional): Number of rows to process in each batch (default: 1000)
  - Applies to Parquet streaming; JSON and YAML load full dataset into memory

#### Source Settings

Each source in the `sources` array requires:

- **name** (required): Unique identifier for the source
- **type** (required): Database type - `SqlServer` or `PostgreSql`
- **connectionString** (required): Database connection string
  - For SQL Server: `"Server=myserver.database.windows.net;Database=mydb;User Id=myuser;Password=mypass;"`
  - For PostgreSQL: `"Host=myserver;Database=mydb;Username=myuser;Password=mypass;Port=5432;"`

#### Destination Settings

Each destination in the `destinations` array requires:

- **name** (required): Unique identifier for the destination
- **type** (required): Destination type - `AzureBlobStorage` or `AzureDataLake`
- **authMethod** (optional): Authentication method - `ConnectionString` (default), `ServicePrincipal`, `ManagedIdentity`, `Identity`, or `SasToken`
- **containerName** (required for AzureBlobStorage): Azure Blob Storage container name
- **fileSystemName** (required for AzureDataLake): Azure Data Lake file system name

**Authentication Options:**

1. **ConnectionString** (Traditional - uses account key)
   ```yaml
   - name: "my-destination"
     type: "AzureBlobStorage"
     authMethod: "ConnectionString"
     connectionString: "DefaultEndpointsProtocol=https;AccountName=myaccount;AccountKey=mykey;..."
     containerName: "my-container"
   ```

2. **ServicePrincipal** (Recommended for production - Azure AD/Entra ID)
   ```yaml
   - name: "my-destination"
     type: "AzureBlobStorage"
     authMethod: "ServicePrincipal"
     storageAccountUrl: "https://myaccount.blob.core.windows.net"
     tenantId: "00000000-0000-0000-0000-000000000000"
     clientId: "11111111-1111-1111-1111-111111111111"
     clientSecret: "your-client-secret"
     containerName: "my-container"
   ```

3. **ManagedIdentity** (Best for Azure resources - no secrets needed)
   ```yaml
   # System-assigned managed identity
   - name: "my-destination"
     type: "AzureBlobStorage"
     authMethod: "ManagedIdentity"
     storageAccountUrl: "https://myaccount.blob.core.windows.net"
     containerName: "my-container"

   # User-assigned managed identity
   - name: "my-destination"
     type: "AzureBlobStorage"
     authMethod: "ManagedIdentity"
     storageAccountUrl: "https://myaccount.blob.core.windows.net"
     clientId: "22222222-2222-2222-2222-222222222222"
     containerName: "my-container"
   ```

4. **SasToken** (Time-limited access)
   ```yaml
   - name: "my-destination"
     type: "AzureBlobStorage"
     authMethod: "SasToken"
     storageAccountUrl: "https://myaccount.blob.core.windows.net"
     sasToken: "sv=2023-01-03&ss=b&srt=sco&sp=rwdlacx&se=2024-12-31T23:59:59Z&..."
     containerName: "my-container"
   ```

**Required IAM Permissions:**
- For ServicePrincipal and ManagedIdentity: The identity must have **Storage Blob Data Contributor** role on the storage account or container

📘 **[See detailed authentication guide](AUTHENTICATION.md)** for setup instructions, security best practices, and troubleshooting.

#### Export Settings

Each export in the `exports` array supports:

- **sourceName** (required): Name of the source database (must match a source name)
- **query** OR **tableName** (required): SQL query or table name to export
  - Both `query` and `tableName` support Scriban templates (see templates section below)
- **destinationName** (required): Name of the destination to export to (must match a destination name)
- **outputName** (required): Name/path of the output file - supports Scriban templates (see below)
  - Static examples: `"data.parquet"`, `"exports/users.json"`
  - Template examples: `"{{ now.YYYY }}/{{ now.MM }}/data.parquet"` creates `2024/01/data.parquet`
  - Should end with appropriate extension: `.parquet`, `.json`, or `.yaml`/`.yml`
- **format** (optional): Output format - `parquet`, `json`, or `yaml` (default: `parquet`)
- **description** (optional): Human-readable description for logging

### Scriban Templates

Both `outputName` and `query` (and `tableName`) fields support **Scriban templates** for dynamic generation. This enables:
- Dynamic date-based folder structures (Hive-style partitioning)
- Dynamic SQL queries with date filtering
- Source/destination names in paths
- And much more

#### Available Context

Templates have access to the following context:

**Export properties:**
- `export.query` - SQL query (if specified)
- `export.tableName` - Table name (if specified)
- `export.format` - Output format (parquet, json, yaml)
- `export.description` - Export description

**Source properties:**
- `source.name` - Source database name
- `source.type` - Source type (SqlServer, PostgreSql)

**Destination properties:**
- `destination.name` - Destination name
- `destination.type` - Destination type
- `destination.containerName` - Container name

**Date/Time properties** (both `now` for local time and `utcNow` for UTC):

| Property | Description | Example |
|----------|-------------|---------|
| `now.year` | Year (numeric) | `2024` |
| `now.YYYY` | Year (4-digit string) | `"2024"` |
| `now.YY` | Year (2-digit string) | `"24"` |
| `now.month` | Month (numeric) | `1` |
| `now.MM` | Month (2-digit string) | `"01"` |
| `now.M` | Month (1-2 digit string) | `"1"` |
| `now.monthName` | Full month name | `"January"` |
| `now.monthNameShort` | Short month name | `"Jan"` |
| `now.day` | Day (numeric) | `15` |
| `now.DD` | Day (2-digit string) | `"15"` |
| `now.D` | Day (1-2 digit string) | `"15"` |
| `now.hour` | Hour (numeric) | `14` |
| `now.HH` | Hour (2-digit string) | `"14"` |
| `now.minute` | Minute (numeric) | `30` |
| `now.mm` | Minute (2-digit string) | `"30"` |
| `now.second` | Second (numeric) | `45` |
| `now.ss` | Second (2-digit string) | `"45"` |
| `now.weekOfYear` | ISO week number | `3` |
| `now.WW` | Week (2-digit string) | `"03"` |
| `now.quarter` | Quarter (1-4) | `1` |
| `now.Q` | Quarter string | `"1"` |
| `now.dayOfWeek` | Day name | `"Monday"` |
| `now.dayOfWeekShort` | Day abbreviation | `"Mon"` |
| `now.dayOfWeekNumber` | Day number (1-7) | `1` |
| `now.datePath` | YYYY/MM/DD | `"2024/01/15"` |
| `now.dateTimePath` | YYYY/MM/DD/HH | `"2024/01/15/14"` |
| `now.yearMonth` | YYYY-MM | `"2024-01"` |
| `now.yearMonthDay` | YYYY-MM-DD | `"2024-01-15"` |
| `now.timestamp` | YYYYMMdd_HHmmss | `"20240115_143045"` |
| `now.ISO8601Date` | ISO date | `"2024-01-15"` |
| `now.ISO8601DateTime` | ISO datetime | `"2024-01-15T14:30:45"` |
| `now.unixTimestamp` | Unix epoch seconds | `1705329045` |

#### Output Name Template Examples

**Daily partitioning:**
```yaml
outputName: "{{ now.YYYY }}/{{ now.MM }}/{{ now.DD }}/data.parquet"
# Result: 2024/01/15/data.parquet
```

**Using composite properties:**
```yaml
outputName: "{{ now.datePath }}/users-{{ source.name }}.parquet"
# Result: 2024/01/15/users-production-db.parquet
```

**Hourly partitioning:**
```yaml
outputName: "logs/{{ now.dateTimePath }}/events-{{ now.mm }}.parquet"
# Result: logs/2024/01/15/14/events-30.parquet
```

**Week-based partitioning:**
```yaml
outputName: "reports/{{ now.YYYY }}/week-{{ now.WW }}/weekly-report.parquet"
# Result: reports/2024/week-03/weekly-report.parquet
```

**Month name folders:**
```yaml
outputName: "sales/{{ now.YYYY }}/{{ now.monthName }}/summary.json"
# Result: sales/2024/January/summary.json
```

**Including source and destination:**
```yaml
outputName: "{{ source.name }}/{{ destination.containerName }}/{{ now.yearMonthDay }}/export.parquet"
# Result: production-db/prod-exports/2024-01-15/export.parquet
```

**Quarter-based:**
```yaml
outputName: "financial/{{ now.YYYY }}/Q{{ now.Q }}/report.parquet"
# Result: financial/2024/Q1/report.parquet
```

**UTC timestamps for global systems:**
```yaml
outputName: "global/{{ utcNow.datePath }}/data-{{ utcNow.unixTimestamp }}.parquet"
# Result: global/2024/01/15/data-1705329045.parquet
```

**Dynamic format extension:**
```yaml
outputName: "exports/{{ now.datePath }}/data.{{ export.format }}"
# Result: exports/2024/01/15/data.parquet
```

#### Query Template Examples

**Dynamic date range filtering (last 30 days):**
```yaml
query: |
  SELECT * FROM Orders 
  WHERE OrderDate >= DATEADD(day, -30, '{{ now.YYYY }}-{{ now.MM }}-{{ now.DD }}')
  AND OrderDate < '{{ now.YYYY }}-{{ now.MM }}-{{ now.DD }}'
# Renders to: ... WHERE OrderDate >= DATEADD(day, -30, '2024-01-15') AND OrderDate < '2024-01-15'
```

**Current month data only:**
```yaml
query: |
  SELECT * FROM Sales 
  WHERE Year = {{ now.YYYY }} 
  AND Month = {{ now.month }}
# Renders to: ... WHERE Year = 2024 AND Month = 1
```

**Dynamic table name based on source:**
```yaml
query: "SELECT * FROM {{ source.name }}_customers WHERE Active = 1"
# Renders to: SELECT * FROM production-db_customers WHERE Active = 1
```

**First day of current month filter:**
```yaml
query: |
  SELECT * FROM Transactions 
  WHERE TransactionDate >= '{{ now.YYYY }}-{{ now.MM }}-01'
  AND TransactionDate < DATEADD(month, 1, '{{ now.YYYY }}-{{ now.MM }}-01')
# Renders to: ... WHERE TransactionDate >= '2024-01-01' AND ...
```

**Quarter-based filtering:**
```yaml
query: |
  SELECT * FROM FinancialData 
  WHERE Year = {{ now.YYYY }} 
  AND Quarter = {{ now.Q }}
# Renders to: ... WHERE Year = 2024 AND Quarter = 1
```

**Week-based data extraction:**
```yaml
query: |
  SELECT * FROM WeeklyStats 
  WHERE Year = {{ now.YYYY }} 
  AND WeekNumber = {{ now.weekOfYear }}
# Renders to: ... WHERE Year = 2024 AND WeekNumber = 3
```

**Dynamic partition filtering:**
```yaml
query: |
  SELECT * FROM PartitionedData 
  WHERE partition_date = '{{ now.YYYY }}-{{ now.MM }}-{{ now.DD }}'
# Renders to: ... WHERE partition_date = '2024-01-15'
```

**Dynamic table name with template:**
```yaml
tableName: "{{ source.name }}_events_{{ now.YYYY }}"
# Generates: SELECT * FROM production-db_events_2024
```

### Custom Parameters

Define default parameters in YAML and override from command line:

**config.yaml:**
```yaml
# Define default parameters
parameters:
  environment: "dev"
  region: "us-east-1"
  startDate: "2024-01-01"

exports:
  - sourceName: "production-db"
    query: |
      SELECT * FROM Orders
      WHERE OrderDate >= '{{ parameters.startDate }}'
        AND Region = '{{ parameters.region }}'
    destinationName: "storage"
    outputName: "data/{{ parameters.environment }}/{{ parameters.region }}/orders-{{ utcNow.date }}.parquet"
    format: "parquet"
```

**Command line (uses YAML defaults):**
```bash
BlobBridge config.yaml
```

**Command line (override for production):**
```bash
BlobBridge config.yaml \
  --param environment=production \
  --param region=eu-west-1 \
  --param startDate=2024-03-01
```

**Priority:** Command line parameters override YAML parameters.

📘 **[See Custom Parameters guide](CUSTOM-PARAMETERS.md)** for detailed documentation and examples

## Usage

```bash
BlobBridge config.yaml
```

**With custom parameters:**
```bash
BlobBridge config.yaml --param environment=prod --param region=us-east-1
```

### Examples

#### Export from Multiple Database Types (SQL Server + PostgreSQL)

```yaml
sources:
  # SQL Server source
  - name: "production-sqlserver"
    type: "SqlServer"
    connectionString: "Server=prod.database.windows.net;Database=ProdDB;User Id=user;Password=pass;"

  # PostgreSQL source
  - name: "analytics-postgres"
    type: "PostgreSql"
    connectionString: "Host=postgres-server.com;Database=analytics;Username=pguser;Password=pgpass;Port=5432;"

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    connectionString: "DefaultEndpointsProtocol=https;AccountName=myaccount;..."
    containerName: "exports"

batchSize: 1000

exports:
  # Export from SQL Server
  - sourceName: "production-sqlserver"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "sqlserver/customers-{{ now.yearMonthDay }}.parquet"
    format: "parquet"
    description: "Export customers from SQL Server"

  # Export from PostgreSQL with custom query
  - sourceName: "analytics-postgres"
    query: "SELECT * FROM user_metrics WHERE created_at >= '{{ now.YYYY }}-{{ now.MM }}-01'"
    destinationName: "storage"
    outputName: "postgres/metrics-{{ now.yearMonth }}.json"
    format: "json"
    description: "Export monthly metrics from PostgreSQL"
```

#### Export from Multiple Sources

```yaml
sources:
  - name: "production-db"
    type: "SqlServer"
    connectionString: "Server=prod.database.windows.net;..."

  - name: "analytics-db"
    type: "SqlServer"
    connectionString: "Server=analytics.database.windows.net;..."

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    connectionString: "..."
    containerName: "exports"

exports:
  # Export from production database
  - sourceName: "production-db"
    tableName: "Customers"
    destinationName: "storage"
    outputName: "customers-prod.parquet"
    format: "parquet"

  # Export from analytics database
  - sourceName: "analytics-db"
    query: "SELECT * FROM UserMetrics WHERE Date >= '2024-01-01'"
    destinationName: "storage"
    outputName: "metrics.parquet"
    format: "parquet"
```

#### Cross-Database and Multi-Destination Exports

```yaml
sources:
  - name: "prod-db"
    type: "SqlServer"
    connectionString: "..."

  - name: "reporting-db"
    type: "SqlServer"
    connectionString: "..."

destinations:
  - name: "production"
    type: "AzureBlobStorage"
    connectionString: "..."
    containerName: "prod-exports"

  - name: "archive"
    type: "AzureBlobStorage"
    connectionString: "..."
    containerName: "archive"

exports:
  # Production DB → Production Storage
  - sourceName: "prod-db"
    tableName: "Customers"
    destinationName: "production"
    outputName: "customers.parquet"
    format: "parquet"

  # Reporting DB → Archive Storage (historical data)
  - sourceName: "reporting-db"
    query: "SELECT * FROM Orders WHERE OrderDate < '2023-01-01'"
    destinationName: "archive"
    outputName: "old-orders.parquet"
    format: "parquet"
```

#### Same Table from Different Sources

```yaml
sources:
  - name: "prod-db"
    type: "SqlServer"
    connectionString: "..."

  - name: "dev-db"
    type: "SqlServer"
    connectionString: "..."

destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    connectionString: "..."
    containerName: "exports"

exports:
  # Same table from production database
  - sourceName: "prod-db"
    tableName: "Products"
    destinationName: "storage"
    outputName: "products-prod.parquet"
    format: "parquet"

  # Same table from development database (for comparison)
  - sourceName: "dev-db"
    tableName: "Products"
    destinationName: "storage"
    outputName: "products-dev.json"
    format: "json"
```

## Data Sources

The tool supports multiple database types as sources:

### SQL Server

- **Type**: `SqlServer`
- **Connection String Examples**:
  - Azure SQL: `Server=myserver.database.windows.net;Database=mydb;User Id=user;Password=pass;`
  - Windows Auth: `Server=localhost;Database=mydb;Trusted_Connection=True;`
  - SQL Auth: `Server=localhost;Database=mydb;User Id=sa;Password=pass;`

### PostgreSQL (Future Support)

- **Type**: `PostgreSql`
- **Connection String Example**: `Host=localhost;Database=mydb;Username=user;Password=pass;`
- **Status**: Configuration supported, implementation pending

### Use Cases for Multiple Sources

1. **Multi-Database Consolidation**: Export data from multiple databases to a single storage location
2. **Environment Comparison**: Compare production vs. development data
3. **Cross-System Integration**: Combine data from different systems
4. **Federated Queries**: Export related data from different databases
5. **Migration Scenarios**: Copy data from old to new systems

## Destinations

  - name: "archive"
    type: "AzureBlobStorage"
    connectionString: "DefaultEndpointsProtocol=https;AccountName=archive;..."
    containerName: "historical-data"

exports:
  # Export to production
  - tableName: "Customers"
    destinationName: "production"
    outputName: "customers.parquet"
    format: "parquet"
    description: "All customers to production"

  # Export to archive
  - query: "SELECT * FROM Orders WHERE OrderDate < '2023-01-01'"
    destinationName: "archive"
    outputName: "old-orders.parquet"
    format: "parquet"
    description: "Historical orders to archive"
```

#### Export with Custom Query

```yaml
exports:
  - query: |
      SELECT 
        OrderId,
        OrderDate,
        CustomerName,
        TotalAmount
      FROM Orders
      WHERE OrderDate >= '2024-01-01'
    destinationName: "production"
    outputName: "orders-2024.parquet"
    format: "parquet"
    description: "Orders from 2024"
```

#### Same Data to Multiple Destinations

```yaml
exports:
  # Export products to production (Parquet for analytics)
  - tableName: "Products"
    destinationName: "production"
    outputName: "products.parquet"
    format: "parquet"
    description: "Products for production analytics"

  # Export same products to development (JSON for testing)
  - tableName: "Products"
    destinationName: "development"
    outputName: "products-test.json"
    format: "json"
    description: "Products for development testing"
```

#### Multiple Exports with Different Formats

```yaml
exports:
  - query: "SELECT * FROM Users WHERE Active = 1"
    destinationName: "production"
    outputName: "active-users.parquet"
    format: "parquet"

  - query: "SELECT * FROM Users WHERE Active = 0"
    destinationName: "production"
    outputName: "inactive-users.json"
    format: "json"

  - tableName: "Orders"
    destinationName: "production"
    outputName: "orders.yaml"
    format: "yaml"
```

## Destinations

The tool supports routing exports to different Azure Storage accounts and containers. This is useful for:

- **Environment Separation**: Production vs. Development vs. Archive
- **Cost Optimization**: Different storage tiers for different data types
- **Compliance**: Separate storage for different data classifications
- **Team Isolation**: Different teams accessing different storage accounts

### Example Use Cases

1. **Production and Archive**: Current data to hot storage, historical data to cool storage
2. **Multi-Region**: Export same data to storage accounts in different regions
3. **Team Workspaces**: Export data to team-specific containers
4. **Format-Specific Storage**: Parquet files to analytics account, JSON to web API account

## Output Formats

### Parquet (Recommended for Large Datasets)

- **Extension**: `.parquet`
- **Compression**: Snappy compression enabled
- **Streaming**: Yes - processes data in batches
- **Best for**: Large datasets, analytics, data warehousing
- **File size**: Smallest (compressed columnar format)

```yaml
- query: "SELECT * FROM LargeTable"
  outputBlobName: "data.parquet"
  format: "parquet"
```

### JSON

- **Extension**: `.json`
- **Compression**: None
- **Streaming**: No - loads full dataset into memory
- **Best for**: API consumption, web applications, small-to-medium datasets
- **Format**: Indented JSON array with camelCase property names
- **Special handling**:
  - DateTime values: ISO 8601 format (`2024-01-15T10:30:00Z`)
  - Binary data: Base64 encoded
  - GUIDs: String format

```yaml
- query: "SELECT * FROM Users"
  outputBlobName: "users.json"
  format: "json"
```

Example output:
```json
[
  {
    "userId": 1,
    "userName": "John Doe",
    "createdDate": "2024-01-15T10:30:00Z",
    "isActive": true
  }
]
```

### YAML

- **Extension**: `.yaml` or `.yml`
- **Compression**: None
- **Streaming**: No - loads full dataset into memory
- **Best for**: Configuration files, human-readable exports, documentation
- **Special handling**:
  - DateTime values: `yyyy-MM-dd HH:mm:ss` format
  - Binary data: Base64 encoded
  - GUIDs: String format

```yaml
- query: "SELECT * FROM Config"
  outputBlobName: "config.yaml"
  format: "yaml"
```

Example output:
```yaml
- userId: 1
  userName: John Doe
  createdDate: 2024-01-15 10:30:00
  isActive: true
```

## Output

The tool provides:

1. **Configuration Summary**: Shows connection details and number of exports
2. **Export List**: Table showing all configured exports
3. **Progress Bars**: Real-time progress for each export
4. **Results Summary**: Detailed table with rows, file size, and duration for each export
5. **Final Summary**: Success/failure counts

### Sample Output

```
BlobBridge - Export SQL data to Azure Storage (Parquet)

Loading configuration from: config.yaml
✓ Configuration loaded successfully

╭────────────────────┬──────────────────────────╮
│ Setting            │ Value                    │
├────────────────────┼──────────────────────────┤
│ SQL Server         │ Server=...***********    │
│ Storage Account    │ DefaultEnd...*********** │
│ Container          │ sql-exports              │
│ Exports Count      │ 3                        │
│ Batch Size         │ 1000                     │
╰────────────────────┴──────────────────────────╯

Exports to process:
╭───┬────────────────────────┬──────────────────────────┬─────────────────╮
│ # │ Query/Table            │ Output Blob              │ Description     │
├───┼────────────────────────┼──────────────────────────┼─────────────────┤
│ 1 │ Query: SELECT * FRO... │ active-users.parquet     │ Active users    │
│ 2 │ Table: Orders          │ orders.parquet           │ All orders      │
╰───┴────────────────────────┴──────────────────────────┴─────────────────╯

✓ Active users → active-users.parquet (15,234 rows, 2.45 MB, 3.2s)
✓ All orders → orders.parquet (125,678 rows, 18.92 MB, 12.5s)

╭────────────────────────┬─────────┬────────┬──────────┬──────────╮
│ Export                 │ Status  │   Rows │     Size │ Duration │
├────────────────────────┼─────────┼────────┼──────────┼──────────┤
│ active-users.parquet   │ Success │ 15,234 │  2.45 MB │     3.2s │
│ orders.parquet         │ Success │125,678 │ 18.92 MB │    12.5s │
╰────────────────────────┴─────────┴────────┴──────────┴──────────╯

╭──────────────────╮
│ Export Summary   │
├──────────────────┤
│ Successful: 2    │
│ Failed: 0        │
│ Total: 2         │
╰──────────────────╯

Success! All data exported to Azure Storage
```

## Data Type Mapping

SQL Server types are automatically mapped to Parquet types:

| SQL Server Type | Parquet Type |
|----------------|--------------|
| BIT            | Boolean      |
| TINYINT        | Byte         |
| SMALLINT       | Int16        |
| INT            | Int32        |
| BIGINT         | Int64        |
| REAL           | Float        |
| FLOAT          | Double       |
| DECIMAL/MONEY  | Decimal      |
| DATETIME/DATE  | DateTime     |
| DATETIMEOFFSET | DateTimeOffset |
| UNIQUEIDENTIFIER | Guid      |
| VARCHAR/NVARCHAR | String    |
| VARBINARY      | ByteArray    |

## Performance Tips

1. **Choose the Right Format**:
   - **Parquet**: Best for large datasets (>10K rows), analytics, and data warehousing
   - **JSON**: Best for small-to-medium datasets (<50K rows), API integration
   - **YAML**: Best for small datasets (<10K rows), human-readable output

2. **Batch Size** (Parquet only): Adjust `batchSize` based on your data:
   - Larger batches (5000-10000): Better for wide tables with many columns
   - Smaller batches (500-1000): Better for narrow tables or limited memory

3. **Memory Considerations**:
   - Parquet: Low memory usage (streaming)
   - JSON/YAML: Entire dataset loaded into memory

4. **Query Optimization**: Use appropriate WHERE clauses and indexes in your queries

3. **Parallel Processing**: Run multiple instances with different config files for parallel exports

4. **Network**: Ensure good network connectivity to both SQL Server and Azure Storage

## Error Handling

- Failed exports will not stop other exports from running
- Detailed error messages are displayed for each failed export
- Exit code is 0 for complete success, 1 if any export fails

## License

MIT

