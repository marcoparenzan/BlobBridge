# Azure Event Hub Support

BlobBridge supports Azure Event Hubs as a destination for **streaming database data in real-time**. Unlike storage destinations (Blob/Data Lake) that create files, Event Hub destinations send the entire query result as a single event containing all rows in JSON, YAML, or Parquet format, enabling real-time analytics, monitoring, and event-driven architectures.

## When to Use Azure Event Hubs

### ✅ Use Event Hubs When:

- **Real-Time Streaming**: Need to process data immediately as it's generated
- **Event-Driven Architecture**: Building microservices with event-based communication
- **Live Analytics**: Real-time dashboards, monitoring, and alerting
- **Change Data Capture (CDC)**: Streaming database changes to downstream systems
- **IoT Telemetry**: High-volume device data ingestion
- **Log Aggregation**: Centralized real-time log collection
- **Stream Processing**: Integration with Azure Stream Analytics, Apache Spark, Databricks

### ⚠️ Use Blob/Data Lake Storage When:

- **Batch Processing**: Data processed on a schedule (hourly, daily, weekly)
- **Historical Archives**: Long-term storage for compliance or auditing
- **Large File Exports**: Need complete dataset as Parquet/JSON/YAML files
- **Cost Optimization**: Lower per-GB storage costs vs streaming throughput costs

---

## Key Differences: Event Hub vs Storage

| Feature | Blob/Data Lake Storage | Azure Event Hubs |
|---------|----------------------|------------------|
| **Data Model** | Files (Parquet/JSON/YAML) | Events (JSON messages) |
| **Processing** | Batch (scheduled exports) | Stream (real-time events) |
| **Latency** | Minutes to hours | Seconds to milliseconds |
| **Use Case** | Historical analysis, ML training | Real-time analytics, monitoring |
| **Retention** | Unlimited (pay per GB) | 1-90 days (pay per throughput) |
| **Output** | Single file per export | Single event per export |
| **Format** | User-selectable format | JSON/YAML/Parquet (all rows) |

---

## Configuration

### Destination Type

Use `type: "EventHub"` or `type: "AzureEventHub"` for Event Hub destinations:

```yaml
destinations:
  - name: "my-eventhub"
    type: "EventHub"
    authMethod: "ManagedIdentity"
    eventHubNamespace: "myeventhubns.servicebus.windows.net"
    eventHubName: "stream-data"
```

### Key Configuration Differences

**Storage Destinations:**
```yaml
destinations:
  - name: "storage"
    type: "AzureBlobStorage"
    containerName: "exports"

exports:
  - destinationName: "storage"
    outputName: "data/export.parquet"  # File path
    format: "parquet"  # File format
```

**Event Hub Destinations:**
```yaml
destinations:
  - name: "eventhub"
    type: "EventHub"
    eventHubName: "stream"

exports:
  - destinationName: "eventhub"
    outputName: "partitionKey=orders,type=sales"  # Event properties (metadata)
    format: "json"  # Optional: json (default), yaml, or parquet
```

---

## Authentication Methods

Event Hub supports **ConnectionString** and **Identity** authentication:

### 1. Connection String (Simple Setup)

```yaml
destinations:
  - name: "eventhub-dev"
    type: "EventHub"
    authMethod: "ConnectionString"
    connectionString: "Endpoint=sb://myeventhubns.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=yourkey"
    eventHubName: "my-events"
```

**Get Connection String:**
```bash
# From Azure Portal: Event Hubs Namespace → Shared access policies → Connection string
# Or via Azure CLI:
az eventhubs namespace authorization-rule keys list \
  --resource-group myRG \
  --namespace-name myeventhubns \
  --name RootManageSharedAccessKey \
  --query primaryConnectionString -o tsv
```

### 2. Service Principal (Recommended for Production)

```yaml
destinations:
  - name: "eventhub-prod"
    type: "EventHub"
    authMethod: "ServicePrincipal"
    eventHubNamespace: "myeventhubns"  # Or "myeventhubns.servicebus.windows.net"
    tenantId: "00000000-0000-0000-0000-000000000000"
    clientId: "11111111-1111-1111-1111-111111111111"
    clientSecret: "your-client-secret"
    eventHubName: "production-events"
```

**Required Azure Permissions:**
```bash
# Grant Azure Event Hubs Data Sender role
az role assignment create \
  --assignee {service-principal-id} \
  --role "Azure Event Hubs Data Sender" \
  --scope /subscriptions/{subscription}/resourceGroups/{rg}/providers/Microsoft.EventHub/namespaces/{namespace}
```

### 3. Managed Identity (Best for Azure)

**System-Assigned:**
```yaml
destinations:
  - name: "eventhub-mi"
    type: "EventHub"
    authMethod: "ManagedIdentity"
    eventHubNamespace: "myeventhubns.servicebus.windows.net"
    eventHubName: "telemetry-stream"
```

**User-Assigned:**
```yaml
destinations:
  - name: "eventhub-mi-user"
    type: "EventHub"
    authMethod: "ManagedIdentity"
    eventHubNamespace: "myeventhubns"
    clientId: "22222222-2222-2222-2222-222222222222"  # User-assigned MI
    eventHubName: "audit-stream"
```

**Setup Steps:**
```bash
# Enable managed identity on Azure resource (VM/App Service/AKS)
az vm identity assign --name myVM --resource-group myRG

# Get principal ID
PRINCIPAL_ID=$(az vm identity show --name myVM --resource-group myRG --query principalId -o tsv)

# Grant Event Hubs Data Sender role
az role assignment create \
  --assignee $PRINCIPAL_ID \
  --role "Azure Event Hubs Data Sender" \
  --scope /subscriptions/{subscription}/resourceGroups/{rg}/providers/Microsoft.EventHub/namespaces/{namespace}
```

---

## Identity-Based Pattern (Recommended)

Use centralized identity management:

```yaml
identities:
  - name: "prod-eventhub-sp"
    type: "ServicePrincipal"
    tenantId: "00000000-0000-0000-0000-000000000000"
    clientId: "11111111-1111-1111-1111-111111111111"
    clientSecret: "your-secret"

destinations:
  # Telemetry stream
  - name: "telemetry-hub"
    type: "EventHub"
    authMethod: "Identity"
    identityName: "prod-eventhub-sp"  # Reuse credentials
    eventHubNamespace: "myeventhubns"
    eventHubName: "telemetry"

  # Application events
  - name: "app-events-hub"
    type: "EventHub"
    authMethod: "Identity"
    identityName: "prod-eventhub-sp"  # Same credentials
    eventHubNamespace: "myeventhubns"
    eventHubName: "app-events"

  # Audit logs
  - name: "audit-hub"
    type: "EventHub"
    authMethod: "Identity"
    identityName: "prod-eventhub-sp"  # Same credentials
    eventHubNamespace: "myeventhubns"
    eventHubName: "audit-logs"
```

---

## Event Format

### How Data is Streamed

The entire query result is sent as a **single Event Hub event** containing all rows:

```sql
-- SQL Query
SELECT OrderId, CustomerId, OrderAmount, OrderDate 
FROM Orders 
WHERE OrderDate = '2024-01-15'
```

**Result (3 rows):**
```
OrderId | CustomerId | OrderAmount | OrderDate
--------|------------|-------------|------------
1001    | C001       | 250.00      | 2024-01-15
1002    | C002       | 150.00      | 2024-01-15
1003    | C001       | 300.00      | 2024-01-15
```

**Event Hub Output (1 event with all rows):**

**JSON Format (default):**
```json
[
  {
    "OrderId": 1001,
    "CustomerId": "C001",
    "OrderAmount": 250.00,
    "OrderDate": "2024-01-15T00:00:00"
  },
  {
    "OrderId": 1002,
    "CustomerId": "C002",
    "OrderAmount": 150.00,
    "OrderDate": "2024-01-15T00:00:00"
  },
  {
    "OrderId": 1003,
    "CustomerId": "C001",
    "OrderAmount": 300.00,
    "OrderDate": "2024-01-15T00:00:00"
  }
]
```

**YAML Format:**
```yaml
- OrderId: 1001
  CustomerId: C001
  OrderAmount: 250.00
  OrderDate: '2024-01-15T00:00:00'
- OrderId: 1002
  CustomerId: C002
  OrderAmount: 150.00
  OrderDate: '2024-01-15T00:00:00'
- OrderId: 1003
  CustomerId: C001
  OrderAmount: 300.00
  OrderDate: '2024-01-15T00:00:00'
```

**Parquet Format:**
- Binary columnar format
- ContentType: `application/octet-stream`
- Ideal for large datasets and analytics workloads

### Event Properties (Custom Metadata)

The `outputName` field is **repurposed as event properties** (metadata/headers):

```yaml
exports:
  - sourceName: "production-db"
    query: "SELECT * FROM Orders"
    destinationName: "eventhub"
    outputName: "partitionKey=orders,type=sales,region=US"  # Event properties
```

**Generated Event:**
```json
// Event Body (ContentType: application/json)
[
  {
    "OrderId": 1001,
    "CustomerId": "C001",
    "OrderAmount": 250.00
  },
  // ... more rows
]

// Event Properties (metadata)
{
  "partitionKey": "orders",
  "type": "sales",
  "region": "US"
}
```

**Format:** `key1=value1,key2=value2,key3=value3`

---

## Use Cases

### 1. Real-Time Sales Dashboard

```yaml
exports:
  - sourceName: "production-db"
    query: |
      SELECT 
        OrderId,
        CustomerId,
        OrderAmount,
        OrderDate
      FROM Orders
      WHERE OrderDate >= DATEADD(hour, -1, GETDATE())
    destinationName: "eventhub-prod"
    outputName: "stream=sales,type=hourly,timestamp={{ utcNow.unixTimestamp }}"
    description: "Stream last hour sales for real-time dashboard"
```

**Consumer (Azure Stream Analytics, Power BI):**
- Real-time revenue tracking
- Sales velocity metrics
- Live order monitoring

### 2. IoT Telemetry Streaming

```yaml
exports:
  - sourceName: "production-db"
    query: |
      SELECT 
        DeviceId,
        Temperature,
        Humidity,
        Pressure,
        Timestamp
      FROM DeviceTelemetry
      WHERE Timestamp >= DATEADD(minute, -5, GETDATE())
    destinationName: "eventhub-mi"
    outputName: "source=iot,stream=telemetry,interval=5min"
    description: "Stream last 5 minutes of device telemetry"
```

**Consumer (Azure Functions, Logic Apps):**
- Anomaly detection alerts
- Predictive maintenance
- Real-time device monitoring

### 3. Change Data Capture (CDC)

```yaml
exports:
  - sourceName: "production-db"
    query: |
      SELECT 
        ChangeId,
        TableName,
        Operation,
        RecordId,
        ChangedData,
        ChangeTimestamp
      FROM ChangeLog
      WHERE ChangeTimestamp >= DATEADD(minute, -1, GETDATE())
    destinationName: "eventhub-prod"
    outputName: "eventType=cdc,database={{ source.name }}"
    description: "Stream database changes every minute"
```

**Consumer (Databricks, Synapse):**
- Data lake synchronization
- Downstream system updates
- Audit trail processing

### 4. Application Event Streaming

```yaml
exports:
  - sourceName: "reporting-db"
    query: |
      SELECT 
        EventId,
        UserId,
        EventType,
        EventData,
        CreatedAt
      FROM ApplicationEvents
      WHERE CreatedAt >= DATEADD(second, -30, GETDATE())
    destinationName: "eventhub-mi"
    outputName: "category=app-events,env=production"
    description: "Stream application events every 30 seconds"
```

**Consumer (Application Insights, custom analytics):**
- User behavior analysis
- Feature usage tracking
- Error monitoring

---

## Performance Considerations

### Single Event per Export

BlobBridge sends the entire query result as a single event:

- All rows are loaded into memory and serialized
- Single event sent to Event Hub
- Event size limited by Event Hub max message size (~1MB)

### Large Datasets

```yaml
# For large datasets, consider limiting rows
exports:
  - sourceName: "production-db"
    query: |
      SELECT TOP 1000 * 
      FROM LargeTable 
      WHERE Timestamp >= DATEADD(minute, -5, GETDATE())
    destinationName: "eventhub-prod"
    # Limit result size to stay within Event Hub message limits
```

**Recommendations:**
- **Small to Medium datasets** (<1000 rows): Use JSON/YAML format
- **Large datasets** (>1000 rows): Use Parquet format for better compression
- **Very large datasets**: Consider using Blob Storage instead or filter query results
- **Memory usage**: All rows loaded in memory before sending

**Event Hub Limits:**
- Standard tier: 1 MB max message size
- Premium tier: 1 MB max message size
- Each export creates 1 event regardless of row count

---

## Integration Examples

### Azure Stream Analytics

```sql
-- Query events from Event Hub in Azure Stream Analytics
SELECT 
    OrderId,
    CustomerId,
    OrderAmount,
    System.Timestamp() AS EventTime
FROM 
    [BlobBridgeEventHub]
WHERE 
    OrderAmount > 1000
```

### Azure Functions (C#)

```csharp
[FunctionName("ProcessOrders")]
public static async Task Run(
    [EventHubTrigger("my-events", Connection = "EventHubConnection")] 
    EventData[] events,
    ILogger log)
{
    foreach (var eventData in events)
    {
        // Deserialize array of orders from single event
        var orders = JsonSerializer.Deserialize<List<Order>>(eventData.EventBody);
        log.LogInformation($"Processing {orders.Count} orders");

        foreach (var order in orders)
        {
            log.LogInformation($"Order: {order.OrderId}");
        }

        // Access custom properties
        var partitionKey = eventData.Properties["partitionKey"];
        var type = eventData.Properties["type"];
    }
}
```

### Databricks (PySpark)

```python
# Read from Event Hub in Databricks
from pyspark.sql import SparkSession

spark = SparkSession.builder.getOrCreate()

connectionString = "Endpoint=sb://myeventhubns..."
ehConf = {
    'eventhubs.connectionString': connectionString
}

df = spark \
    .readStream \
    .format("eventhubs") \
    .options(**ehConf) \
    .load()

# Parse JSON events
from pyspark.sql.functions import from_json, schema_of_json

parsed_df = df.select(
    from_json(col("body").cast("string"), schema).alias("data")
)

# Real-time processing
query = parsed_df \
    .writeStream \
    .format("console") \
    .start()
```

---

## Scheduling Real-Time Exports

Use a scheduler to run BlobBridge at regular intervals for near-real-time streaming:

### Azure Functions Timer Trigger

```csharp
[FunctionName("StreamDatabaseChanges")]
public static async Task Run(
    [TimerTrigger("*/30 * * * * *")] TimerInfo timer,  // Every 30 seconds
    ILogger log)
{
    // Run BlobBridge CLI
    await ProcessRunner.RunAsync("BlobBridge", "--config config.yaml");
}
```

### Kubernetes CronJob

```yaml
apiVersion: batch/v1
kind: CronJob
metadata:
  name: BlobBridge-stream
spec:
  schedule: "*/1 * * * *"  # Every minute
  jobTemplate:
    spec:
      template:
        spec:
          containers:
          - name: BlobBridge
            image: BlobBridge:latest
            args: ["--config", "/config/config.yaml"]
```

### Azure DevOps Pipeline

```yaml
schedules:
- cron: "*/5 * * * *"  # Every 5 minutes
  displayName: Stream database changes
  branches:
    include:
    - main

steps:
- script: BlobBridge --config config.yaml
  displayName: 'Run BlobBridge'
```

---

## Security Best Practices

### 1. Use Managed Identity

Eliminate secrets for Azure-hosted workloads:

```yaml
destinations:
  - name: "secure-hub"
    type: "EventHub"
    authMethod: "ManagedIdentity"
    eventHubNamespace: "myeventhubns.servicebus.windows.net"
    eventHubName: "secure-stream"
```

### 2. Principle of Least Privilege

Grant only **Data Sender** role:

```bash
# Azure Event Hubs Data Sender (send only)
az role assignment create \
  --assignee {principal-id} \
  --role "Azure Event Hubs Data Sender" \
  --scope {eventhub-namespace-resource-id}

# Avoid using Owner or Contributor roles
```

### 3. Use Azure Key Vault

Store connection strings securely:

```bash
# Store in Key Vault
az keyvault secret set \
  --vault-name myKeyVault \
  --name EventHubConnectionString \
  --value "Endpoint=sb://..."

# Reference in app
export EVENT_HUB_CONN=$(az keyvault secret show \
  --vault-name myKeyVault \
  --name EventHubConnectionString \
  --query value -o tsv)
```

### 4. Enable Azure Private Link

Restrict Event Hub access to private network.

---

## Troubleshooting

### "This request is not authorized"

**Cause:** Missing RBAC permissions.

**Solution:**
```bash
# Verify role assignment
az role assignment list --assignee {principal-id} --scope {eventhub-namespace-scope}

# Add required role
az role assignment create \
  --assignee {principal-id} \
  --role "Azure Event Hubs Data Sender" \
  --scope {eventhub-namespace-scope}
```

### "The specified Event Hub does not exist"

**Cause:** Event Hub name incorrect or not created.

**Solution:**
```bash
# List Event Hubs in namespace
az eventhubs eventhub list \
  --resource-group myRG \
  --namespace-name myeventhubns \
  --query "[].name" -o table

# Create Event Hub if needed
az eventhubs eventhub create \
  --resource-group myRG \
  --namespace-name myeventhubns \
  --name my-events \
  --partition-count 4 \
  --message-retention 1
```

### "Event is too large to fit in a batch"

**Cause:** Single row exceeds Event Hub batch size limit (~1MB).

**Solution:** Reduce query result set or split large columns.

---

## Cost Optimization

### 1. Use Standard Tier for Development

```bash
# Standard tier: Pay-as-you-go pricing
az eventhubs namespace create \
  --resource-group myRG \
  --name myeventhubns \
  --location eastus \
  --sku Standard \
  --capacity 1  # 1 Throughput Unit
```

### 2. Scale Throughput Units

```bash
# Monitor throughput and scale TUs
az monitor metrics list \
  --resource {eventhub-namespace-resource-id} \
  --metric IncomingMessages \
  --interval PT1M

# Scale up TUs
az eventhubs namespace update \
  --resource-group myRG \
  --name myeventhubns \
  --capacity 4  # 4 TUs
```

### 3. Use Auto-Inflate

```bash
# Enable auto-inflate (Standard/Premium tier)
az eventhubs namespace update \
  --resource-group myRG \
  --name myeventhubns \
  --enable-auto-inflate true \
  --maximum-throughput-units 10
```

---

## References

- [Azure Event Hubs Documentation](https://docs.microsoft.com/en-us/azure/event-hubs/)
- [Event Hubs Best Practices](https://docs.microsoft.com/en-us/azure/event-hubs/event-hubs-best-practices)
- [Azure Event Hubs SDKs](https://docs.microsoft.com/en-us/azure/event-hubs/sdks)
- [BlobBridge Authentication Guide](AUTHENTICATION.md)
- [BlobBridge Identity Pattern Guide](IDENTITY-PATTERN.md)

