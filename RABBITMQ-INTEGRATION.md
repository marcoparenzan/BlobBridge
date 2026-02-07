# RabbitMQ Integration

This document describes how to use BlobBridge with RabbitMQ as a destination for real-time message streaming.

## Overview

RabbitMQ is an open-source message broker that implements the Advanced Message Queuing Protocol (AMQP). BlobBridge can export query results directly to RabbitMQ queues or exchanges, enabling real-time data streaming and event-driven architectures.

## Features

- ✅ Direct publishing to RabbitMQ queues
- ✅ Support for exchanges with routing keys
- ✅ SSL/TLS encryption
- ✅ Custom message headers
- ✅ Persistent and non-persistent messages
- ✅ Durable, exclusive, and auto-delete queue options
- ✅ JSON message serialization
- ✅ Batch processing for high throughput

## Configuration

### Basic RabbitMQ Destination

```yaml
destinations:
  - name: rabbit-orders
    type: RabbitMQ
    rabbitMQHost: localhost
    rabbitMQPort: 5672
    rabbitMQUsername: guest
    rabbitMQPassword: guest
    rabbitMQVirtualHost: /
    rabbitMQQueueName: orders-queue
```

### With Exchange and Routing Key

```yaml
destinations:
  - name: rabbit-events
    type: RabbitMQ
    rabbitMQHost: rabbitmq.example.com
    rabbitMQPort: 5672
    rabbitMQUsername: app-user
    rabbitMQPassword: ${RABBITMQ_PASSWORD}
    rabbitMQVirtualHost: /production
    rabbitMQExchange: events
```

### With SSL/TLS

```yaml
destinations:
  - name: rabbit-secure
    type: RabbitMQ
    rabbitMQHost: secure-rabbitmq.example.com
    rabbitMQPort: 5671
    rabbitMQUsername: secure-user
    rabbitMQPassword: ${RABBITMQ_PASSWORD}
    rabbitMQUseSsl: true
    rabbitMQQueueName: secure-queue
```

### Queue Options

```yaml
destinations:
  - name: rabbit-custom
    type: RabbitMQ
    rabbitMQHost: localhost
    rabbitMQQueueName: custom-queue
    rabbitMQDurable: true        # Queue survives broker restart
    rabbitMQExclusive: false     # Queue can be accessed by multiple connections
    rabbitMQAutoDelete: false    # Queue is not deleted when last consumer disconnects
    rabbitMQPersistent: true     # Messages survive broker restart
```

## Properties Reference

### Required Properties

| Property | Description | Example |
|----------|-------------|---------|
| `rabbitMQHost` | RabbitMQ server hostname or IP | `localhost` |

### Optional Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `rabbitMQPort` | int | 5672 | RabbitMQ server port (5671 for SSL) |
| `rabbitMQVirtualHost` | string | `/` | Virtual host name |
| `rabbitMQUsername` | string | `guest` | Authentication username |
| `rabbitMQPassword` | string | `guest` | Authentication password |
| `rabbitMQQueueName` | string | - | Target queue name (if using queues) |
| `rabbitMQExchange` | string | - | Target exchange name (if using exchanges) |
| `rabbitMQUseSsl` | bool | false | Enable SSL/TLS encryption |
| `rabbitMQDurable` | bool | true | Queue survives broker restart |
| `rabbitMQExclusive` | bool | false | Queue is exclusive to this connection |
| `rabbitMQAutoDelete` | bool | false | Auto-delete queue when unused |
| `rabbitMQPersistent` | bool | true | Messages survive broker restart |

**Note**: Either `rabbitMQQueueName` or `rabbitMQExchange` must be specified.

## Export Configuration

### Basic Queue Export

```yaml
exports:
  - sourceName: sql-prod
    destinationName: rabbit-orders
    query: SELECT * FROM Orders WHERE OrderDate >= DATEADD(hour, -1, GETUTCDATE())
    outputName: ""
    format: json
    description: Stream recent orders to RabbitMQ
```

### With Custom Headers and Routing

The `outputName` field is repurposed for message properties and headers:

```yaml
exports:
  - sourceName: sql-prod
    destinationName: rabbit-events
    query: SELECT * FROM CustomerEvents
    outputName: "routingKey=customer.created,exchange=events,priority=high,source=sql"
    format: json
```

This will:
- Publish to the `events` exchange
- Use `customer.created` as routing key
- Add custom headers: `priority=high`, `source=sql`

### Property Format

Custom properties in `outputName` use the format: `key1=value1,key2=value2`

Special keys:
- `routingKey`: Overrides the routing key
- `exchange`: Overrides the exchange name

All other keys are added as message headers.

## Message Format

Each row from the query result is published as a separate JSON message:

```json
{
  "orderId": 12345,
  "customerId": "CUST-001",
  "orderDate": "2024-01-15T10:30:00",
  "totalAmount": 599.99,
  "status": "Pending"
}
```

### Message Properties

- **ContentType**: `application/json`
- **Persistent**: Configurable (default: true)
- **Headers**: Custom headers from `outputName`

## Examples

### Example 1: Real-time Order Processing

```yaml
sources:
  - name: ecommerce-db
    type: SqlServer
    connectionString: "Server=localhost;Database=ECommerce;Integrated Security=true;"

destinations:
  - name: order-processing
    type: RabbitMQ
    rabbitMQHost: rabbitmq.internal
    rabbitMQPort: 5672
    rabbitMQUsername: app-user
    rabbitMQPassword: ${RABBITMQ_PASSWORD}
    rabbitMQExchange: orders
    rabbitMQPersistent: true

exports:
  - sourceName: ecommerce-db
    destinationName: order-processing
    query: |
      SELECT 
        OrderId,
        CustomerId,
        OrderDate,
        TotalAmount,
        Status
      FROM Orders
      WHERE ProcessedToQueue = 0
    outputName: "routingKey=order.new,exchange=orders,type=new-order"
    description: Export unprocessed orders to RabbitMQ
```

### Example 2: Event Streaming with Priority

```yaml
destinations:
  - name: event-stream
    type: RabbitMQ
    rabbitMQHost: localhost
    rabbitMQQueueName: high-priority-events
    rabbitMQDurable: true
    rabbitMQPersistent: true

exports:
  - sourceName: analytics-db
    destinationName: event-stream
    query: |
      SELECT 
        EventId,
        EventType,
        UserId,
        Timestamp,
        Data
      FROM Events
      WHERE Priority = 'High'
        AND ProcessedAt IS NULL
    outputName: "priority=9,category=analytics"
```

### Example 3: Multi-tenant Routing

```yaml
destinations:
  - name: tenant-events
    type: RabbitMQ
    rabbitMQHost: rabbitmq.cloud.com
    rabbitMQPort: 5671
    rabbitMQUseSsl: true
    rabbitMQUsername: tenant-app
    rabbitMQPassword: ${RABBITMQ_PASSWORD}
    rabbitMQExchange: tenant.events

exports:
  - sourceName: saas-db
    destinationName: tenant-events
    query: |
      SELECT 
        TenantId,
        EventType,
        Data,
        CreatedAt
      FROM TenantEvents
      WHERE SyncedToQueue = 0
    outputName: "routingKey=tenant.{{ source.name }}.event,tenantId={{ export.tableName }}"
```

## Best Practices

### 1. Queue Declaration

- Enable `rabbitMQDurable` for production queues to survive broker restarts
- Use `rabbitMQPersistent` messages for critical data
- Set `rabbitMQAutoDelete: false` for long-lived queues

### 2. Performance

- RabbitMQ handles high-throughput scenarios well
- Messages are published asynchronously for optimal performance
- Progress is reported every 1,000 messages

### 3. Security

- Always use SSL/TLS in production (`rabbitMQUseSsl: true`)
- Store passwords in environment variables
- Use dedicated RabbitMQ users with minimal permissions

### 4. Routing Strategies

**Direct Routing (Queue)**:
```yaml
rabbitMQQueueName: orders-queue
outputName: ""
```

**Topic Routing (Exchange)**:
```yaml
rabbitMQExchange: events
outputName: "routingKey=order.created"
```

**Fanout (Broadcast)**:
```yaml
rabbitMQExchange: broadcast
outputName: ""  # No routing key needed
```

### 5. Error Handling

- Connection errors are logged and the export fails
- Use RabbitMQ's dead-letter exchanges for failed message handling
- Monitor queue lengths to detect processing issues

## Monitoring

### Progress Reports

BlobBridge reports progress during publishing:

```
Connecting to SQL Server (5%)
Executing query (20%)
Sending to RabbitMQ (40%)
Sent 1000 messages to RabbitMQ (45%)
Sent 2000 messages to RabbitMQ (50%)
...
Completed (100%)
```

### RabbitMQ Management

Monitor queues and exchanges using:
- RabbitMQ Management UI (http://localhost:15672)
- `rabbitmqctl` command-line tools
- RabbitMQ monitoring plugins

## Architecture Patterns

### 1. Event Sourcing

```yaml
exports:
  - sourceName: order-db
    destinationName: event-store
    query: SELECT * FROM OrderEvents WHERE PublishedAt IS NULL
    outputName: "routingKey=events.orders,aggregate=Order"
```

### 2. Change Data Capture (CDC)

```yaml
exports:
  - sourceName: product-db
    destinationName: cdc-stream
    query: |
      SELECT 
        ProductId,
        'UPDATE' as EventType,
        LastModifiedAt,
        JSON_FOR_UPDATE(...) as Payload
      FROM Products
      WHERE LastModifiedAt > @LastSync
    outputName: "routingKey=cdc.products,operation=update"
```

### 3. Data Pipeline

```
SQL Database → BlobBridge → RabbitMQ → Consumer Applications
                                ↓
                         Processing Queue → Workers
                                ↓
                         Storage/Analytics
```

## Troubleshooting

### Connection Failed

**Error**: Cannot connect to RabbitMQ server

**Solutions**:
- Verify `rabbitMQHost` and `rabbitMQPort`
- Check firewall rules
- Ensure RabbitMQ service is running
- Verify credentials

### Queue Not Found

**Error**: Queue does not exist

**Solutions**:
- Ensure `rabbitMQQueueName` is specified
- Queue will be auto-created if it doesn't exist
- Check virtual host permissions

### SSL/TLS Errors

**Error**: SSL connection failed

**Solutions**:
- Verify `rabbitMQUseSsl: true`
- Use port 5671 for SSL connections
- Ensure RabbitMQ SSL is properly configured
- Check certificate validity

## Comparison with Other Messaging Destinations

| Feature | RabbitMQ | Azure Event Hub | Azure Service Bus |
|---------|----------|-----------------|-------------------|
| Protocol | AMQP, MQTT, STOMP | AMQP, HTTP | AMQP, HTTP |
| Hosting | Self-hosted, Cloud | Azure only | Azure only |
| Routing | Advanced (exchanges, bindings) | Partition-based | Queue/Topic-based |
| Message TTL | Yes | Yes | Yes |
| Dead-letter | Yes | Yes | Yes |
| Message Size | Configurable | Up to 1 MB | Up to 256 KB (1 MB Premium) |
| Ordering | Per queue | Per partition | Per session |

## Complete Example

```yaml
identities: []

sources:
  - name: production-db
    type: SqlServer
    connectionString: "Server=prod-sql;Database=Sales;User Id=app;Password=${SQL_PASSWORD};"

destinations:
  - name: rabbitmq-events
    type: RabbitMQ
    rabbitMQHost: rabbitmq.production.local
    rabbitMQPort: 5671
    rabbitMQVirtualHost: /sales
    rabbitMQUsername: sales-app
    rabbitMQPassword: ${RABBITMQ_PASSWORD}
    rabbitMQUseSsl: true
    rabbitMQExchange: sales.events
    rabbitMQPersistent: true
    rabbitMQDurable: true

batchSize: 1000

exports:
  - sourceName: production-db
    destinationName: rabbitmq-events
    query: |
      SELECT 
        OrderId,
        CustomerId,
        OrderDate,
        TotalAmount,
        Status,
        Region
      FROM Orders
      WHERE CreatedDate >= DATEADD(minute, -5, GETUTCDATE())
        AND PublishedToQueue = 0
    outputName: "routingKey=order.new,region={{ export.query }},priority=normal"
    format: json
    description: Stream new orders to RabbitMQ every 5 minutes
```

## Next Steps

- Review [Event Hub Integration](AZURE-EVENT-HUB.md) for Azure-native messaging
- Check [Service Bus Integration](AZURE-SERVICE-BUS.md) for enterprise messaging
- See [Configuration Reference](README.md) for all options

