# Architecture

One .NET 11 console application (`src/BlobBridge`) and its tests (`src/BlobBridge.Tests`).

| Folder | Content |
|---|---|
| `Commands` | `SqlCommand`, the only command: console output and the loop over the exports. |
| `Configuration` | `ConfigLoader` (YAML) and `ConfigValidator` (every check that needs no connection). |
| `Models` | The configuration and the template context. |
| `Services/Exports` | `SqlExportService` opens the source and runs the query; `ParquetTable` maps rows to Parquet. |
| `Services/Destinations` | One handler per destination type, chosen by `DestinationHandlerFactory`. |
| `Services/Messaging` | `MessageChunker` splits a result into message bodies. |
| `Services/Utilities` | Credentials, templates, row reading. |

## Flow of one export

1. The templates of `outputName`, `tableName` and `query` are rendered.
2. The source is opened (with a Microsoft Entra token when it names an identity) and the query gives a data reader.
3. The handler of the destination consumes the reader and returns rows and bytes:
   - **storage** writes a temporary file and uploads it;
   - **brokers** (`MessageDestinationHandler`) take bodies from `MessageChunker` and send them through an
     `IMessageSink`, the only part that knows the service.

## Decisions

- Parquet columns are always optional: the driver does not tell reliably whether a column can be null, and a NULL
  written as 0 or false corrupts data silently.
- A result is split only when it exceeds the limit, so small exports keep producing one message.
- JSON and YAML keep the column names as the query returns them.
- BlobBridge has its own Event Hubs and Service Bus code; nothing is shared with other projects for now.
- Build output goes to `D:\Dev\BuildArtifacts\BlobBridge` when present, to `artifacts/` otherwise, or under
  `BUILD_ARTIFACTS` (see `Directory.Build.props`).

## Tests

`dotnet test src/BlobBridge.slnx -c Release`. They need no external service: they cover NULLs in Parquet, message
splitting, validation, templates, and they load, validate and render the example files of the repository.
