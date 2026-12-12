# Using BlobBridge

## Installation

**From a release:** download the archive for your system from
[Releases](https://github.com/marcoparenzan/BlobBridge/releases), extract it and run `BlobBridge`. The builds are
self-contained: .NET does not need to be installed.

**From source** (needs the .NET 11 SDK, currently in preview):

```bash
dotnet build src/BlobBridge.slnx -c Release
dotnet run --project src/BlobBridge -c Release -- config.yaml
```

## Command line

```bash
blobbridge <CONFIG_FILE> [--param key=value]... 
```

`--param` (`-p`) can be repeated. A value given on the command line replaces the one with the same name in the
`parameters` section of the file. The exit code is 0 when every export succeeded and 1 otherwise.

## The configuration file

```yaml
identities: []     # optional, reusable credentials
sources: []        # where to read
destinations: []   # where to deliver
parameters: {}     # optional, default values for templates
batchSize: 1000    # optional, rows per Parquet row group (storage destinations)
exports: []        # what to move
```

Keys are camelCase. An unknown key is an error. The whole file is checked before anything is connected.

### Sources

| Key | |
|---|---|
| `name` | Required, unique. |
| `type` | `SqlServer` or `PostgreSql`. |
| `connectionString` | Required, also with an identity. |
| `identityName` | Optional. Signs in with a Microsoft Entra token from that identity. |

With `identityName`, leave the password out of the connection string (and, for SQL Server, the user too; PostgreSQL
still needs `Username`, set to the name of the Entra principal). The principal needs a database user:

```sql
-- Azure SQL
CREATE USER [my-app] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [my-app];
-- Azure Database for PostgreSQL flexible server
SELECT * FROM pgaadauth_create_principal('my-app', false, false);
```

### Identities

```yaml
identities:
  - name: deploy
    type: ServicePrincipal
    tenantId: "..."
    clientId: "..."
    clientSecret: "..."
  - name: vm
    type: ManagedIdentity          # system-assigned
  - name: shared
    type: ManagedIdentity          # user-assigned
    managedIdentityClientId: "..."
```

The file holds secrets when you write them in it: keep it out of source control.

### Destinations

Every destination has a unique `name` and a `type`.

| `type` | Also needs |
|---|---|
| `AzureBlobStorage` | `containerName` (created if missing) |
| `AzureDataLake` | `fileSystemName` (created if missing) |
| `EventHub` | `eventHubName` |
| `ServiceBus` | `queueName` or `topicName` |
| `RabbitMQ` | `rabbitMQHost`, and `rabbitMQQueueName` or `rabbitMQExchange` |

#### Authentication of the Azure destinations

| `authMethod` | Keys | Notes |
|---|---|---|
| `ConnectionString` (default) | `connectionString` | |
| `SasToken` | `storageAccountUrl`, `sasToken` | Storage only. |
| `Identity` | `identityName` | An entry of `identities`. |
| `ServicePrincipal` | `tenantId`, `clientId`, `clientSecret` | Written on the destination. |
| `ManagedIdentity` | none; `clientId` or `managedIdentityClientId` for a user-assigned one | |

The last three also need the address: `storageAccountUrl` (storage), `eventHubNamespace` (Event Hubs) or
`serviceBusNamespace` (Service Bus). Roles to assign: **Storage Blob Data Contributor**,
**Azure Event Hubs Data Sender**, **Azure Service Bus Data Sender**.

A SAS token needs the blob service (`ss=b`), the container and object resource types, and at least the create and
write permissions; give it a short expiry.

#### RabbitMQ keys

`rabbitMQHost`, `rabbitMQPort` (5672), `rabbitMQVirtualHost` (`/`), `rabbitMQUsername` and `rabbitMQPassword`
(`guest`), `rabbitMQUseSsl`, `rabbitMQQueueName`, `rabbitMQExchange`, `rabbitMQDurable` (true),
`rabbitMQExclusive`, `rabbitMQAutoDelete`, `rabbitMQPersistent` (true).

The queue is declared if it does not exist; an exchange must already exist.

#### Size of the messages

A result that fits in one message is sent as one message. A larger one is split: every message is a complete document
(a JSON array, a YAML list or a Parquet file) and carries the property `batchIndex`, starting from 0.

| Key | |
|---|---|
| `maxMessageBytes` | Default 900,000 (Event Hubs), 200,000 (Service Bus), 8,000,000 (RabbitMQ). |
| `maxRowsPerMessage` | Optional limit of rows. |

Messages are sent one at a time. If one fails, those already sent stay sent, and running again sends them again.

### Exports

| Key | |
|---|---|
| `sourceName`, `destinationName` | Required. |
| `tableName` or `query` | One of the two; both accept templates. |
| `format` | `parquet` (default), `json` or `yaml`. |
| `outputName` | Storage: path of the file, required, replaced if it exists. Brokers: message properties, optional. |
| `description` | Optional, shown while running. |

For brokers `outputName` is a list `key=value,key2=value2`:

```yaml
outputName: "subject=orders,correlationId={{ utcNow.unixTimestamp }}"
```

On Service Bus `sessionId`, `messageId`, `correlationId`, `subject`, `replyTo` and `partitionKey` are also set as the
system properties of the same name (a split result gets `messageId-1`, `messageId-2`, ...). On RabbitMQ `routingKey`
and `exchange` replace the ones of the destination.

## Formats

| | Parquet | JSON | YAML |
|---|---|---|---|
| NULL | null | `null` | empty value |
| Names | column names | column names | column names |
| Dates | timestamp (offsets converted to UTC) | ISO 8601 | `yyyy-MM-dd HH:mm:ss` |
| Binary | binary | Base64 | Base64 |
| Memory, storage | one batch at a time | whole result | whole result |

In Parquet every column is optional, `TIME` is written as text and `DECIMAL` as `decimal(38,18)`.

## Templates

`tableName`, `query` and `outputName` are Scriban templates.

| Name | Members |
|---|---|
| `now`, `utcNow` | `year` `YYYY` `YY` `month` `MM` `M` `monthName` `monthNameShort` `day` `DD` `D` `hour` `HH` `H` `minute` `mm` `m` `second` `ss` `s` `weekOfYear` `WW` `quarter` `Q` `dayOfWeek` `dayOfWeekShort` `dayOfWeekNumber` `date` `datePath` `dateTimePath` `yearMonth` `yearMonthDay` `timestamp` `ISO8601Date` `ISO8601DateTime` `ISO8601Full` `unixTimestamp` `unixTimestampMillis` `timeZone` `offset` |
| `export` | `query` `tableName` `format` `description` |
| `source` | `name` `type` |
| `destination` | `name` `type` `containerName` |
| `parameters` | your own |

```yaml
outputName: "{{ source.name }}/{{ now.datePath }}/data.{{ export.format }}"
query: "SELECT * FROM Orders WHERE Region = '{{ parameters.region }}' AND OrderDate < '{{ utcNow.date }}'"
outputName: "{{ parameters.environment ?? 'dev' }}/data.json"
```

A member or parameter that does not exist renders as nothing, without an error.

> **Templates in queries are text substitution.** A parameter value becomes part of the SQL. Never pass values that
> come from someone you do not trust, and give the database account read access only.
