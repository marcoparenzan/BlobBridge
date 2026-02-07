# PostgreSQL Support

BlobBridge fully supports PostgreSQL databases as data sources. This document provides PostgreSQL-specific information and examples.

## Connection Strings

PostgreSQL connection strings follow the Npgsql format:

```
Host=myserver;Database=mydb;Username=myuser;Password=mypass;Port=5432;
```

### Common Connection String Parameters

- `Host` - PostgreSQL server hostname or IP address
- `Port` - Server port (default: 5432)
- `Database` - Database name
- `Username` - PostgreSQL username
- `Password` - User password
- `SSL Mode` - SSL/TLS mode (optional): `Disable`, `Prefer`, `Require`
- `Timeout` - Connection timeout in seconds (optional)
- `Command Timeout` - Command execution timeout (optional)

### Azure Database for PostgreSQL

```yaml
sources:
  - name: "azure-postgres"
    type: "PostgreSql"
    connectionString: "Host=myserver.postgres.database.azure.com;Database=mydb;Username=myuser@myserver;Password=mypass;SSL Mode=Require;"
```

### PostgreSQL with SSL

```yaml
sources:
  - name: "postgres-ssl"
    type: "PostgreSql"
    connectionString: "Host=secure-server.com;Database=mydb;Username=user;Password=pass;SSL Mode=Require;Trust Server Certificate=true;"
```

## PostgreSQL-Specific SQL Features

When writing queries for PostgreSQL sources, you can use PostgreSQL-specific syntax and functions:

### Date/Time Functions

```yaml
exports:
  # Using PostgreSQL interval arithmetic
  - sourceName: "postgres-db"
    query: |
      SELECT * FROM orders 
      WHERE created_at >= NOW() - INTERVAL '30 days'
    destinationName: "storage"
    outputName: "recent-orders.parquet"
```

### Type Casting

```yaml
exports:
  # PostgreSQL-style type casting
  - sourceName: "postgres-db"
    query: |
      SELECT * FROM events 
      WHERE event_date >= '{{ now.YYYY }}-{{ now.MM }}-01'::timestamp
    destinationName: "storage"
    outputName: "monthly-events.parquet"
```

### JSON Queries (PostgreSQL specific)

```yaml
exports:
  # Querying JSONB columns
  - sourceName: "postgres-db"
    query: |
      SELECT 
        id,
        data->>'name' as name,
        data->>'email' as email,
        (data->>'age')::int as age
      FROM users
      WHERE data->>'active' = 'true'
    destinationName: "storage"
    outputName: "users.json"
    format: "json"
```

### Array Functions

```yaml
exports:
  # Using PostgreSQL array functions
  - sourceName: "postgres-db"
    query: |
      SELECT 
        id,
        name,
        array_length(tags, 1) as tag_count,
        array_to_string(tags, ', ') as tags_string
      FROM products
    destinationName: "storage"
    outputName: "products.parquet"
```

## Data Type Mapping

PostgreSQL data types are automatically mapped to appropriate output formats:

| PostgreSQL Type | Parquet Type | JSON Type | YAML Type |
|----------------|--------------|-----------|-----------|
| `integer`, `bigint` | `int64` | `number` | `number` |
| `smallint` | `int16` | `number` | `number` |
| `numeric`, `decimal` | `decimal` | `number` | `string` |
| `real`, `double precision` | `double` | `number` | `number` |
| `boolean` | `boolean` | `boolean` | `boolean` |
| `varchar`, `text` | `string` | `string` | `string` |
| `timestamp`, `timestamptz` | `datetime` | `ISO8601 string` | `YAML datetime` |
| `date` | `date` | `ISO8601 string` | `YAML date` |
| `uuid` | `string` | `string` | `string` |
| `bytea` | `byte[]` | `Base64 string` | `Base64 string` |
| `jsonb`, `json` | `string` | `string (escaped)` | `string` |

## Performance Considerations

### Batch Size

PostgreSQL handles batch processing efficiently. The default batch size of 1000 works well for most scenarios:

```yaml
batchSize: 1000  # Good default for PostgreSQL
```

For very wide tables (many columns), consider reducing the batch size:

```yaml
batchSize: 500  # Better for tables with 100+ columns
```

### Query Optimization

Use PostgreSQL-specific optimization techniques:

```yaml
exports:
  # Using EXPLAIN to optimize
  - sourceName: "postgres-db"
    query: |
      SELECT * FROM large_table
      WHERE indexed_column = '{{ now.YYYY }}-{{ now.MM }}-01'
      AND status = 'active'
    destinationName: "storage"
    outputName: "optimized-export.parquet"
```

### Indexes

Ensure indexes exist on columns used in WHERE clauses for better performance.

## Common Scenarios

### Daily Incremental Export

```yaml
exports:
  - sourceName: "postgres-db"
    query: |
      SELECT * FROM transactions
      WHERE created_at >= CURRENT_DATE
      AND created_at < CURRENT_DATE + INTERVAL '1 day'
    destinationName: "storage"
    outputName: "transactions/{{ now.datePath }}/daily.parquet"
    format: "parquet"
    description: "Daily transaction export"
```

### Partitioned Export with Templates

```yaml
exports:
  - sourceName: "postgres-db"
    query: |
      SELECT * FROM events
      WHERE partition_key = '{{ now.YYYY }}{{ now.MM }}'
      AND created_at >= '{{ now.YYYY }}-{{ now.MM }}-01'::timestamp
    destinationName: "storage"
    outputName: "events/year={{ now.YYYY }}/month={{ now.MM }}/data.parquet"
    format: "parquet"
    description: "Hive-style partitioned export"
```

### Full Table Export

```yaml
exports:
  - sourceName: "postgres-db"
    tableName: "customers"
    destinationName: "storage"
    outputName: "full-export/customers-{{ now.yearMonthDay }}.parquet"
    format: "parquet"
    description: "Full customer table export"
```

## Troubleshooting

### Connection Issues

If you encounter connection issues:

1. **Check firewall rules** - Ensure the PostgreSQL server allows connections from your IP
2. **Verify credentials** - Test connection using `psql` command-line tool
3. **SSL requirements** - Add `SSL Mode=Require` if the server requires SSL
4. **Azure PostgreSQL** - Use username format: `username@servername`

### Query Timeout

If queries timeout, increase the command timeout in the connection string:

```yaml
sources:
  - name: "postgres-db"
    type: "PostgreSql"
    connectionString: "Host=server;Database=db;Username=user;Password=pass;Command Timeout=600;"
```

Or the application sets a 5-minute (300 seconds) timeout by default for all commands.

### Data Type Issues

If you encounter data type conversion issues:

1. **Cast explicitly in query** - Use PostgreSQL's `::type` syntax
2. **Convert to string** - Cast problematic types to `text`: `column::text`
3. **Check JSON output** - For complex types, try JSON or YAML format first

## Examples

See `config.example.yaml` for complete examples including:
- Example 5: PostgreSQL source with date filtering
- Example 15: PostgreSQL with interval arithmetic and templates

## Resources

- [Npgsql Documentation](https://www.npgsql.org/doc/)
- [PostgreSQL Documentation](https://www.postgresql.org/docs/)
- [Azure Database for PostgreSQL](https://docs.microsoft.com/en-us/azure/postgresql/)

