# BlobBridge

[![CI Build](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/ci.yml)
[![Build and Release](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml/badge.svg)](https://github.com/marcoparenzan/BlobBridge/actions/workflows/build-and-release.yml)

A command line tool that runs queries on SQL Server or PostgreSQL and delivers the results to Azure storage or to a
message broker, as described in one YAML file.

| Sources | Destinations | Formats |
|---|---|---|
| SQL Server, Azure SQL, PostgreSQL | Azure Blob Storage, Data Lake Storage Gen2, Event Hubs, Service Bus, RabbitMQ | Parquet, JSON, YAML |

```yaml
sources:
  - name: db
    type: SqlServer
    connectionString: "Server=localhost;Database=Shop;Integrated Security=true;TrustServerCertificate=true"

destinations:
  - name: storage
    type: AzureBlobStorage
    connectionString: "UseDevelopmentStorage=true"
    containerName: exports

exports:
  - sourceName: db
    tableName: dbo.Orders
    destinationName: storage
    outputName: "orders/{{ now.datePath }}/orders.parquet"
    format: parquet
```

```bash
blobbridge config.yaml
```

## What it does

- Several sources, destinations and exports in one run; a failed export does not stop the others, and the exit code is 1.
- [Scriban](https://github.com/scriban/scriban) templates in table names, queries and output names, with date parts and
  your own parameters (`--param region=eu`).
- Authentication with connection strings, SAS tokens, service principals or managed identities, also towards the
  database.
- Large results sent to a broker are split into several messages within its size limit.

## Documentation

- [USAGE](USAGE.md) - installation and configuration
- [ARCHITECTURE](ARCHITECTURE.md) - how the code is organised
- [ROADMAP](ROADMAP.md) and [OPENPOINTS](OPENPOINTS.md) - what is next, and what is not tested or not solved
- [CHANGELOG](CHANGELOG.md)
- Examples: [config.example.yaml](config.example.yaml), [config.identity-example.yaml](config.identity-example.yaml),
  [config-with-parameters-example.yaml](config-with-parameters-example.yaml),
  [config-yaml-cli-params.yaml](config-yaml-cli-params.yaml)

## License

MIT, Copyright (c) 2026 Marco Parenzan.
