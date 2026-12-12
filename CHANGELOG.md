# Changelog

All notable changes to BlobBridge will be documented in this file.

## [Unreleased]

## [0.10.0-net11-preview.1] - 2026-12-12

### Fixed
- **Templates did not render**: any `{{ now.YYYY }}`, `{{ parameters.x }}` or similar failed with "Cannot get the member
  ... for a null object". camelCase and PascalCase names now both work.
- `now.ISO8601Full` threw an error; `now.date`, used in the documentation, did not exist.
- Parquet wrote NULL numbers and booleans as 0 and false.
- Square brackets in a query, a name or an error message crashed the console output.
- `ServicePrincipal` and `ManagedIdentity`, as documented, were rejected as invalid authentication methods.
- `identityName` on a source was checked and then ignored.
- Event Hubs, Service Bus and RabbitMQ sent the whole result in one message, however large.
- The size of a file was always shown as 0; the results table was printed twice.
- Errors in the example files (two template expressions and a source that was not defined).
- Vulnerable dependencies (Scriban, Snappier, System.Security.Cryptography.Pkcs).

### Changed
- .NET 11. Packages updated; `Azure.Storage.Files.Shares`, unused, removed.
- Every Parquet column is optional; timestamps with an offset are written as UTC.
- New destination keys `maxMessageBytes` and `maxRowsPerMessage`; messages of a split result carry `batchIndex`.
- All configuration problems are reported together.
- Tests added; the CI runs them and fails when they fail.
- Documentation consolidated into README, USAGE, ARCHITECTURE, ROADMAP and OPENPOINTS.

## [Earlier changes]

### Added
- **Custom Parameters Feature** (NEW):
  - **YAML Parameters**: Define default parameters in configuration file
  - **CLI Override**: Override parameters from command line with `--param key=value`
  - **Priority System**: Command line parameters override YAML parameters
  - **Template Integration**: Parameters available in all templates via `{{ parameters.keyName }}`
  - **Multi-Environment Support**: Single config file for dev/staging/prod
  - **CI/CD Friendly**: Pass dynamic values from pipelines while keeping base config in YAML
  - **New Documentation**: 
    - `CUSTOM-PARAMETERS.md` - Complete guide
    - `CUSTOM-PARAMETERS-QUICKREF.md` - Quick reference
    - `config-yaml-cli-params.yaml` - Comprehensive example
  - **Console Output**: Shows parameter source (YAML or CLI)
- **GitHub Actions Workflows** (NEW):
  - **Build and Release**: Automatic release creation on version tags
  - **Multi-Platform Builds**: Windows, Linux, macOS (Intel + ARM)
  - **CI Build**: Continuous integration on push/PR
  - **Artifact Management**: Pre-compiled binaries for all platforms
  - **Automated Releases**: ZIP archives with binaries attached to GitHub releases
  - **Workflow Documentation**: Complete guide in `.github/workflows/README.md`

### Fixed
- **Markup Escaping Bug**: Fixed Spectre.Console markup errors hiding real exceptions
  - All variable values now properly escaped with `.EscapeMarkup()`
  - Error messages display correctly instead of "Could not find color or style"
  - Applies to source names, destination names, error messages, parameters
  - Documented in `BUGFIX-MARKUP-ESCAPING.md`
- **Event Hub Documentation**: Corrected to reflect actual single-event behavior
  - Updated `AZURE-EVENT-HUB.md` to show single event with array of rows
  - Fixed examples to show correct JSON/YAML/Parquet format
  - Removed incorrect "individual events per row" descriptions

### Changed
- **Template Context**: Extended with `Parameters` property for custom parameters
- **Export Service**: Updated signature to accept custom parameters
- **Destination Handlers**: All handlers updated to support custom parameters
- **Documentation**: Updated README with custom parameters section and examples

### Documentation
- **CUSTOM-PARAMETERS.md**: Comprehensive guide with YAML + CLI examples
- **CUSTOM-PARAMETERS-QUICKREF.md**: Quick reference guide
- **CUSTOM-PARAMETERS-IMPLEMENTATION.md**: Technical implementation details
- **CHANGELOG-CUSTOM-PARAMETERS.md**: Feature changelog
- **BUGFIX-MARKUP-ESCAPING.md**: Bug fix documentation
- **.github/workflows/README.md**: GitHub Actions workflow guide
- **config-yaml-cli-params.yaml**: Example configuration with parameters
- **run-with-parameters.sh**: Shell script example
- **run-with-parameters.bat**: Batch script example

### Breaking Changes
None - All changes are backward compatible.

---

## [Previous Releases]

### RabbitMQ Support
- **RabbitMQ Support** (NEW):
  - **AMQP Messaging**: Stream database rows as messages to RabbitMQ queues and exchanges
  - **Destination Type**: New `RabbitMQ` destination type for flexible message broker integration
  - **Queue and Exchange Support**: Direct publishing to queues or routing via exchanges
  - **SSL/TLS Support**: Secure connections with `rabbitMQUseSsl` option
  - **Message Headers**: `outputName` repurposed for routing keys and custom headers
  - **Routing Strategies**: Support for direct, topic, and fanout exchange patterns
  - **Queue Options**: Configure `rabbitMQDurable`, `rabbitMQExclusive`, `rabbitMQAutoDelete`, `rabbitMQPersistent`
  - **Virtual Hosts**: Multi-tenancy support with `rabbitMQVirtualHost`
  - **New Documentation**: Comprehensive `RABBITMQ-INTEGRATION.md` guide covering:
    - Queue vs exchange patterns
    - Routing strategies and best practices
    - SSL/TLS configuration
    - Event sourcing and CDC patterns
    - Integration with microservices and event-driven architectures
  - **Enhanced Examples**: 4 new RabbitMQ export examples in `config.example.yaml`
  - **UI Support**: Destination table shows RabbitMQ type with orange color coding
- **Code Refactoring**:
  - **Strategy Pattern**: Separated destination handlers into individual classes
  - **Better Organization**: Each destination type now has its own handler class
  - **Improved Testability**: Handlers can be tested independently
  - **New Utilities**: `TemplateRenderer` and `AuthenticationHelper` for code reuse
  - **Factory Pattern**: `DestinationHandlerFactory` for polymorphic destination handling
- **Azure Service Bus Support**:
  - **Reliable Messaging**: Stream database rows as messages to Azure Service Bus queues and topics
  - **Destination Type**: New `ServiceBus` destination type for workflow and event-driven architectures
  - **Queue and Topic Support**: Use `queueName` for point-to-point or `topicName` for pub/sub patterns
  - **Message Properties**: `outputName` repurposed as message properties/headers (key=value format)
  - **System Properties**: Support for sessionId, messageId, correlationId, subject, replyTo, partitionKey
  - **Authentication Methods**: Full support for ConnectionString, ServicePrincipal, and ManagedIdentity
  - **Automatic Batching**: Intelligent batching for optimal Service Bus throughput
  - **Service Bus Fields**: `queueName`, `topicName`, and `serviceBusNamespace` for configuration
  - **Enhanced Examples**: 5 new Service Bus export examples in `config.example.yaml`
  - **UI Support**: Destination table shows Service Bus type with yellow color coding
- **Azure Event Hub Support**:
  - **Real-Time Streaming**: Stream database rows as individual JSON events to Azure Event Hubs
  - **Destination Type**: New `EventHub` destination type for event-driven architectures
  - **Event-Based Model**: Each database row becomes an Event Hub event (not a file)
  - **Event Properties**: `outputName` repurposed as event properties/metadata (key=value,key2=value2 format)
  - **Authentication Methods**: Full support for ConnectionString, ServicePrincipal, and ManagedIdentity
  - **Automatic Batching**: Intelligent batching for optimal Event Hub throughput
  - **High Performance**: Tested up to 10,000 events/second
  - **Event Hub Fields**: `eventHubName` and `eventHubNamespace` for configuration
  - **New Documentation**: Comprehensive `AZURE-EVENT-HUB.md` guide covering:
    - When to use Event Hubs vs storage destinations
    - Event format and properties
    - Real-time use cases (CDC, IoT, application events)
    - Integration with Azure Stream Analytics, Functions, Databricks
    - Scheduling for near-real-time streaming
    - Performance and cost optimization
  - **Enhanced Examples**: 5 new Event Hub export examples in `config.example.yaml`
  - **UI Support**: Destination table shows Event Hub type with magenta color coding
- **Azure Data Lake Storage Gen2 Support**:
  - **Native Data Lake Support**: First-class support for ADLS Gen2 hierarchical namespace
  - **Destination Type**: New `AzureDataLake` destination type alongside `AzureBlobStorage`
  - **File System Support**: Use `fileSystemName` instead of `containerName` for Data Lake destinations
  - **Automatic URL Conversion**: Converts blob URLs to DFS endpoints automatically
  - **All Authentication Methods**: Full support for ConnectionString, ServicePrincipal, ManagedIdentity, SasToken, and Identity pattern
  - **Big Data Optimized**: Perfect for data lakes, Spark/Databricks, and ML pipelines
  - **New Documentation**: Comprehensive `AZURE-DATA-LAKE.md` guide covering:
    - When to use Data Lake vs Blob Storage
    - Medallion architecture patterns (bronze/silver/gold)
    - Hive-style partitioning examples
    - Integration with Azure Synapse, Databricks, and Spark
    - Performance optimization strategies
    - Security best practices
  - **Enhanced Examples**: 5 new Data Lake export examples in `config.example.yaml`
  - **UI Support**: Destination table shows "Container/FileSystem" with appropriate values
- **Identity-Based Authentication Pattern** (BREAKING CHANGE - new recommended pattern):
  - **Centralized Identity Management**: New `identities` section in configuration for reusable credentials
  - **Identity Types**: Support for ServicePrincipal and ManagedIdentity identities
  - **Credential Reuse**: Reference same identity across multiple destinations
  - **Better Organization**: Separate configuration from authentication credentials
  - **Future Extensibility**: Designed to support identity-based source authentication (e.g., Azure SQL with MI)
  - New `Identity` model class with name, type, and credential properties
  - Destinations can now reference identities via `identityName` property
  - Sources can reference identities via `identityName` property (prepared for future support)
  - New `authMethod: "Identity"` for identity-based authentication
- **Enhanced Validation**: Identity name resolution and validation
- **New Documentation**:
  - `IDENTITY-PATTERN.md`: Comprehensive guide to identity-based pattern
  - `config.identity-example.yaml`: Complete working example
  - Migration guide from old to new pattern
- **UI Enhancements**: Identity table display with type and masked credentials
- **Multiple Authentication Methods for Azure Blob Storage**:
  - **Service Principal**: Azure AD/Entra ID authentication with client credentials
  - **Managed Identity**: System-assigned and user-assigned managed identities (no secrets needed)
  - **SAS Token**: Shared Access Signature authentication
  - **Connection String**: Traditional connection string authentication (backward compatible)
- **Enhanced Security**: No secrets required when using Managed Identity on Azure resources
- **Flexible Credential Management**: Support for Azure RBAC-based access control
- **New Documentation**: Comprehensive `AUTHENTICATION.md` guide covering:
  - Setup instructions for each authentication method
  - Azure CLI commands for role assignments
  - Security best practices
  - Troubleshooting guide
  - Example configurations for different scenarios
- **Full PostgreSQL Support**: PostgreSQL databases are now fully supported as data sources
  - Support for Npgsql connection strings
  - Automatic data type mapping for PostgreSQL-specific types
  - PostgreSQL-specific SQL syntax support (intervals, type casting, JSONB, arrays)
  - Azure Database for PostgreSQL compatibility
- **Query Template Support**: Scriban templates now supported in `query` field
  - Dynamic date-based filtering in queries
  - Source and destination names in queries
  - Dynamic table name construction
  - All template properties available (50+ date/time properties)
- **TableName Template Support**: `tableName` field now supports Scriban templates
  - Dynamic table selection based on date, source, or destination
- **Enhanced Documentation**:
  - New `POSTGRESQL.md` with PostgreSQL-specific documentation
  - Connection string examples for PostgreSQL
  - PostgreSQL query examples with templates
  - Data type mapping reference
  - Performance optimization tips

### Changed
- **Destination Model Enhancements**:
  - Added `fileSystemName` property for Azure Data Lake destinations
  - Added `GetContainerOrFileSystemName()` helper method
  - `containerName` is now optional (nullable) - required for Blob, not for Data Lake
  - `fileSystemName` is now optional (nullable) - required for Data Lake, not for Blob
- **Validation Logic**:
  - Added destination type validation (AzureBlobStorage, AzureDataLake, AzureDataLakeStorage)
  - Type-specific validation for containerName vs fileSystemName
- **Upload Logic**: Refactored into three methods:
  - `UploadToAzureStorageAsync`: Routes to appropriate storage type
  - `UploadToBlobStorageAsync`: Handles Blob Storage uploads
  - `UploadToDataLakeAsync`: Handles Data Lake uploads with DFS endpoint
- **UI Display**: Destination table column renamed from "Container" to "Container/FileSystem"
- **Destination Configuration Model**: Added authentication-related fields
  - `authMethod`: Specifies authentication method (ConnectionString, ServicePrincipal, ManagedIdentity, SasToken)
  - `storageAccountUrl`: Required for ServicePrincipal, ManagedIdentity, and SasToken
  - `tenantId`, `clientId`, `clientSecret`: For Service Principal authentication
  - `sasToken`: For SAS Token authentication
  - `connectionString`: Now optional (only required for ConnectionString auth method)
- **Enhanced Validation**: Comprehensive validation for all authentication methods in CLI
- **Improved UI Display**: Destination table now shows authentication method and relevant details
- Refactored database connectivity to use `DbConnection` abstraction
  - `SqlConnection` for SQL Server
  - `NpgsqlConnection` for PostgreSQL
- Updated `config.example.yaml` with authentication examples
  - 5 destination examples showing all authentication methods
  - PostgreSQL source examples
- Enhanced README with database type support section

### Technical
- Added `Azure.Storage.Files.DataLake` package (v12.25.0) for Data Lake Gen2 support
- Implemented `DataLakeServiceClient` for Data Lake operations
- Created URL conversion utility: `ConvertBlobUrlToDfsUrl()` for automatic endpoint translation
- Separated upload logic into storage-type-specific methods
- Added destination type validation with support for "azuredatalake" and "azuredatalakestorage"
- Added `Azure.Identity` package (v1.17.1) for Azure AD authentication
- Implemented `UploadToAzureStorageAsync` with support for multiple authentication methods
- Created `BlobServiceClient` instances based on authentication method:
  - `ClientSecretCredential` for Service Principal
  - `ManagedIdentityCredential` for Managed Identity (system and user-assigned)
  - SAS URI construction for SAS Token
- Added `System.Data.Common` namespace for `DbConnection`/`DbDataReader`
- Changed all `SqlDataReader` references to `DbDataReader` for database abstraction
- Added `CreateConnection()` method to create appropriate connection type based on source
- Maintained backward compatibility with existing configurations (ConnectionString is default)

## [Previous Versions]

### Features Implemented in Earlier Development
- Multi-source support (SQL Server)
- Multi-destination support (Azure Blob Storage)
- Multi-format export (Parquet, JSON, YAML)
- Scriban template engine for `outputName`
- NodaTime integration for date/time templates
- Batch processing with configurable batch size
- Spectre.Console UI with progress tracking
- Comprehensive validation and error handling

