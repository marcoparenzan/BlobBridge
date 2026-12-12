# Open points

## Not tested against the real service

Verified on 2026-12-12: SQL Server LocalDB to Azurite (Blob Storage) with a connection string, in the three formats.

Not verified: PostgreSQL, Azure SQL, Azure storage accounts, Data Lake, Event Hubs, Service Bus, RabbitMQ, SAS tokens,
and every Microsoft Entra sign-in (identity, service principal, managed identity, on sources and destinations).
The splitting of messages is covered by tests; the sending is not.

## Known limits

- A missing template member or parameter renders as nothing, without an error.
- The progress lines show the output name before the templates are rendered; the final table shows the rendered one.
- `DECIMAL` is written to Parquet as `decimal(38,18)`: columns with more than 18 decimals lose precision.
- `TIME` is written to Parquet as text.
- JSON and YAML exports to storage keep the whole result in memory.
- A split result is not atomic: after a failure, running again sends the first messages again.
