using YamlDotNet.Serialization;

namespace BlobBridge.Models;

/// <summary>
/// Represents a destination for exported data
/// </summary>
public class Destination
{
    [YamlMember(Alias = "name")]
    public string Name { get; set; } = string.Empty;

    [YamlMember(Alias = "type")]
    public string Type { get; set; } = "AzureBlobStorage";

    // ConnectionString, Identity, ServicePrincipal, ManagedIdentity or SasToken
    [YamlMember(Alias = "authMethod")]
    public string AuthMethod { get; set; } = "ConnectionString";

    // Reference to identity (authMethod Identity)
    [YamlMember(Alias = "identityName")]
    public string? IdentityName { get; set; }

    // Written on the destination for authMethod ServicePrincipal or ManagedIdentity
    [YamlMember(Alias = "tenantId")]
    public string? TenantId { get; set; }

    [YamlMember(Alias = "clientId")]
    public string? ClientId { get; set; }

    [YamlMember(Alias = "clientSecret")]
    public string? ClientSecret { get; set; }

    [YamlMember(Alias = "managedIdentityClientId")]
    public string? ManagedIdentityClientId { get; set; }

    // Message destinations: a larger result is split into several messages
    [YamlMember(Alias = "maxMessageBytes")]
    public int? MaxMessageBytes { get; set; }

    [YamlMember(Alias = "maxRowsPerMessage")]
    public int? MaxRowsPerMessage { get; set; }

    // For ConnectionString authentication
    [YamlMember(Alias = "connectionString")]
    public string? ConnectionString { get; set; }

    // For Storage Account URL (required for Identity and SasToken)
    [YamlMember(Alias = "storageAccountUrl")]
    public string? StorageAccountUrl { get; set; }

    // For SAS Token authentication
    [YamlMember(Alias = "sasToken")]
    public string? SasToken { get; set; }

    // Azure Blob Storage specific
    [YamlMember(Alias = "containerName")]
    public string? ContainerName { get; set; }

    // Azure Data Lake Storage Gen2 specific
    [YamlMember(Alias = "fileSystemName")]
    public string? FileSystemName { get; set; }

    // Azure Event Hub specific
    [YamlMember(Alias = "eventHubName")]
    public string? EventHubName { get; set; }

    // Event Hub namespace (for fully qualified namespace)
    [YamlMember(Alias = "eventHubNamespace")]
    public string? EventHubNamespace { get; set; }

    // Azure Service Bus specific
    [YamlMember(Alias = "queueName")]
    public string? QueueName { get; set; }

    [YamlMember(Alias = "topicName")]
    public string? TopicName { get; set; }

    // Service Bus namespace (for fully qualified namespace)
    [YamlMember(Alias = "serviceBusNamespace")]
    public string? ServiceBusNamespace { get; set; }

    // RabbitMQ specific
    [YamlMember(Alias = "rabbitMQHost")]
    public string? RabbitMQHost { get; set; }

    [YamlMember(Alias = "rabbitMQPort")]
    public int? RabbitMQPort { get; set; }

    [YamlMember(Alias = "rabbitMQVirtualHost")]
    public string? RabbitMQVirtualHost { get; set; }

    [YamlMember(Alias = "rabbitMQUsername")]
    public string? RabbitMQUsername { get; set; }

    [YamlMember(Alias = "rabbitMQPassword")]
    public string? RabbitMQPassword { get; set; }

    [YamlMember(Alias = "rabbitMQQueueName")]
    public string? RabbitMQQueueName { get; set; }

    [YamlMember(Alias = "rabbitMQExchange")]
    public string? RabbitMQExchange { get; set; }

    [YamlMember(Alias = "rabbitMQUseSsl")]
    public bool? RabbitMQUseSsl { get; set; }

    [YamlMember(Alias = "rabbitMQDurable")]
    public bool? RabbitMQDurable { get; set; }

    [YamlMember(Alias = "rabbitMQExclusive")]
    public bool? RabbitMQExclusive { get; set; }

    [YamlMember(Alias = "rabbitMQAutoDelete")]
    public bool? RabbitMQAutoDelete { get; set; }

    [YamlMember(Alias = "rabbitMQPersistent")]
    public bool? RabbitMQPersistent { get; set; }

    /// <summary>
    /// Helper to get the container/filesystem/eventhub/queue/topic name based on type
    /// </summary>
    public string GetContainerOrFileSystemName()
    {
        var type = Type.ToLowerInvariant();
        if (type == "azuredatalake" || type == "azuredatalakestorage")
            return FileSystemName ?? string.Empty;

        if (type == "eventhub" || type == "azureeventhub")
            return EventHubName ?? string.Empty;

        if (type == "servicebus" || type == "azureservicebus")
            return QueueName ?? TopicName ?? string.Empty;

        if (type == "rabbitmq" || type == "amqp")
            return RabbitMQQueueName ?? RabbitMQExchange ?? string.Empty;

        return ContainerName ?? string.Empty;
    }
}
