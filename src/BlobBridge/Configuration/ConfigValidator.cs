using BlobBridge.Models;
using BlobBridge.Services.Utilities;

namespace BlobBridge.Configuration;

/// <summary>A problem of a configuration. A warning does not stop the run.</summary>
public sealed record ConfigIssue(string Message, bool IsError = true);

/// <summary>Everything that can be checked before connecting anywhere.</summary>
public static class ConfigValidator
{
    private static readonly string[] BlobTypes = ["azureblobstorage", "blobstorage", "blob"];
    private static readonly string[] LakeTypes = ["azuredatalake", "azuredatalakestorage", "datalake"];
    private static readonly string[] EventHubTypes = ["eventhub", "azureeventhub"];
    private static readonly string[] ServiceBusTypes = ["servicebus", "azureservicebus"];
    private static readonly string[] RabbitTypes = ["rabbitmq", "amqp"];

    public static IReadOnlyList<ConfigIssue> Validate(ExportConfiguration config)
    {
        List<ConfigIssue> issues = [];
        void Error(string message) => issues.Add(new(message));
        void Warning(string message) => issues.Add(new(message, false));
        void Require(string? value, string message)
        {
            if (string.IsNullOrEmpty(value)) Error(message);
        }

        var identities = new HashSet<string>();
        foreach (var identity in config.Identities ?? [])
        {
            if (string.IsNullOrEmpty(identity.Name)) { Error("Identity name is required"); continue; }
            if (!identities.Add(identity.Name)) Error($"Duplicate identity name: '{identity.Name}'");
            switch (identity.Type.ToLowerInvariant())
            {
                case "serviceprincipal":
                    Require(identity.TenantId, $"Identity '{identity.Name}': tenantId is required for ServicePrincipal");
                    Require(identity.ClientId, $"Identity '{identity.Name}': clientId is required for ServicePrincipal");
                    Require(identity.ClientSecret, $"Identity '{identity.Name}': clientSecret is required for ServicePrincipal");
                    break;
                case "managedidentity":
                    break;
                default:
                    Error($"Identity '{identity.Name}': Invalid type '{identity.Type}'. Valid types: ServicePrincipal, ManagedIdentity");
                    break;
            }
        }

        if (config.BatchSize <= 0) Error("batchSize must be greater than zero");

        var sources = new HashSet<string>();
        if (config.Sources is not { Length: > 0 }) Error("At least one source must be configured");
        foreach (var source in config.Sources ?? [])
        {
            if (string.IsNullOrEmpty(source.Name)) { Error("Source name is required"); continue; }
            if (!sources.Add(source.Name)) Error($"Duplicate source name: '{source.Name}'");
            if (!string.IsNullOrEmpty(source.IdentityName) && !identities.Contains(source.IdentityName))
                Error($"Source '{source.Name}': Identity '{source.IdentityName}' not found");
            // An identity signs in; server and database still come from the connection string.
            Require(source.ConnectionString, $"Source '{source.Name}': connectionString is required");
            if (source.Type.ToLowerInvariant() is not ("sqlserver" or "postgresql"))
                Error($"Source '{source.Name}': Type '{source.Type}' is not supported. Supported types: SqlServer, PostgreSql");
        }

        var destinations = new Dictionary<string, Destination>();
        if (config.Destinations is not { Length: > 0 }) Error("At least one destination must be configured");
        foreach (var destination in config.Destinations ?? [])
        {
            if (string.IsNullOrEmpty(destination.Name)) { Error("Destination name is required"); continue; }
            if (!destinations.TryAdd(destination.Name, destination)) Error($"Duplicate destination name: '{destination.Name}'");
            CheckDestination(destination);
        }

        if (config.Exports is not { Length: > 0 }) Error("At least one export configuration is required");
        foreach (var (export, number) in (config.Exports ?? []).Select((e, i) => (e, i + 1)))
        {
            if (string.IsNullOrEmpty(export.SourceName)) Error($"Export #{number}: 'sourceName' is required");
            else if (!sources.Contains(export.SourceName)) Error($"Export #{number}: Source '{export.SourceName}' not found");
            if (string.IsNullOrEmpty(export.Query) && string.IsNullOrEmpty(export.TableName))
                Error($"Export #{number}: Either 'query' or 'tableName' must be specified");

            Destination? destination = null;
            if (string.IsNullOrEmpty(export.DestinationName)) Error($"Export #{number}: 'destinationName' is required");
            else if (!destinations.TryGetValue(export.DestinationName, out destination))
                Error($"Export #{number}: Destination '{export.DestinationName}' not found");

            var format = export.Format.ToLowerInvariant();
            if (format is not ("parquet" or "json" or "yaml" or "yml"))
                Error($"Export #{number}: Invalid format '{export.Format}'. Supported formats: parquet, json, yaml");

            // For the message destinations outputName holds message properties, not a file name.
            if (destination is null || !IsStorage(destination.Type)) continue;
            if (string.IsNullOrEmpty(export.OutputName)) { Error($"Export #{number}: 'outputName' is required"); continue; }
            var extension = format == "yml" ? ".yaml" : "." + format;
            if (!export.OutputName.EndsWith(extension, StringComparison.OrdinalIgnoreCase) &&
                !(extension == ".yaml" && export.OutputName.EndsWith(".yml", StringComparison.OrdinalIgnoreCase)) &&
                !export.OutputName.EndsWith("}}", StringComparison.Ordinal))
                Warning($"Export #{number}: Output name should end with '{extension}' for format '{format}'");
        }

        return issues;

        void CheckDestination(Destination destination)
        {
            var type = destination.Type.ToLowerInvariant();
            var name = $"Destination '{destination.Name}'";
            var isEventHub = EventHubTypes.Contains(type);
            var isServiceBus = ServiceBusTypes.Contains(type);

            if (destination.MaxMessageBytes is <= 0 || destination.MaxRowsPerMessage is <= 0)
                Error($"{name}: maxMessageBytes and maxRowsPerMessage must be greater than zero");

            if (RabbitTypes.Contains(type))
            {
                Require(destination.RabbitMQHost, $"{name}: rabbitMQHost is required for RabbitMQ type");
                if (string.IsNullOrEmpty(destination.RabbitMQQueueName) && string.IsNullOrEmpty(destination.RabbitMQExchange))
                    Error($"{name}: either rabbitMQQueueName or rabbitMQExchange is required for RabbitMQ type");
                return;
            }

            if (!IsStorage(type) && !isEventHub && !isServiceBus)
            {
                Error($"{name}: Invalid type '{destination.Type}'. Valid options: AzureBlobStorage, AzureDataLake, EventHub, ServiceBus, RabbitMQ");
                return;
            }

            if (LakeTypes.Contains(type)) Require(destination.FileSystemName, $"{name}: fileSystemName is required for AzureDataLake type");
            if (BlobTypes.Contains(type)) Require(destination.ContainerName, $"{name}: containerName is required for AzureBlobStorage type");
            if (isEventHub) Require(destination.EventHubName, $"{name}: eventHubName is required for EventHub type");
            if (isServiceBus && string.IsNullOrEmpty(destination.QueueName) == string.IsNullOrEmpty(destination.TopicName))
                Error($"{name}: specify either queueName or topicName");

            var method = destination.AuthMethod.ToLowerInvariant();
            if (method == "connectionstring")
            {
                Require(destination.ConnectionString, $"{name}: connectionString is required for ConnectionString auth method");
                return;
            }
            if (method == "sastoken")
            {
                if (isEventHub || isServiceBus) Error($"{name}: SasToken auth method is not supported for EventHub or ServiceBus destinations");
                Require(destination.StorageAccountUrl, $"{name}: storageAccountUrl is required for SasToken auth method");
                Require(destination.SasToken, $"{name}: sasToken is required for SasToken auth method");
                return;
            }
            if (!AuthenticationHelper.IsTokenMethod(method))
            {
                Error($"{name}: Invalid authMethod '{destination.AuthMethod}'. Valid options: ConnectionString, Identity, ServicePrincipal, ManagedIdentity, SasToken");
                return;
            }

            if (isEventHub) Require(destination.EventHubNamespace, $"{name}: eventHubNamespace is required with {destination.AuthMethod}");
            else if (isServiceBus) Require(destination.ServiceBusNamespace, $"{name}: serviceBusNamespace is required with {destination.AuthMethod}");
            else Require(destination.StorageAccountUrl, $"{name}: storageAccountUrl is required with {destination.AuthMethod}");

            if (method == "identity")
            {
                if (string.IsNullOrEmpty(destination.IdentityName)) Error($"{name}: identityName is required for Identity auth method");
                else if (!identities.Contains(destination.IdentityName)) Error($"{name}: Identity '{destination.IdentityName}' not found");
            }
            else if (method == "serviceprincipal")
            {
                Require(destination.TenantId, $"{name}: tenantId is required for ServicePrincipal");
                Require(destination.ClientId, $"{name}: clientId is required for ServicePrincipal");
                Require(destination.ClientSecret, $"{name}: clientSecret is required for ServicePrincipal");
            }
        }
    }

    private static bool IsStorage(string type) => BlobTypes.Contains(type.ToLowerInvariant()) || LakeTypes.Contains(type.ToLowerInvariant());
}
