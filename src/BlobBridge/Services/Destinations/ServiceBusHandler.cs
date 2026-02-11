using Azure.Messaging.ServiceBus;
using BlobBridge.Models;
using BlobBridge.Services.Exports;
using BlobBridge.Services.Utilities;
using System.Data.Common;
using System.Text;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to Azure Service Bus (queues and topics) for reliable messaging
/// </summary>
public class ServiceBusHandler : DestinationHandlerBase
{
    private readonly SqlExportService _exporter;

    public override string[] SupportedTypes => new[] { "servicebus", "azureservicebus" };

    public ServiceBusHandler(SqlExportService exporter)
    {
        _exporter = exporter;
    }

    public override async Task<int> ExportAsync(
        DbDataReader reader,
        string outputName,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[] identities,
        Dictionary<string, string>? customParameters,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        SetCustomParameters(customParameters);
        var entityType = !string.IsNullOrEmpty(destination.QueueName) ? "queue" : "topic";
        progress?.Report(new ExportProgress { Stage = $"Sending to Service Bus {entityType}", Percentage = 40 });

        return await SendToServiceBusAsync(
            reader, outputName, destination, export, source, identities, progress, cancellationToken);
    }

    private async Task<int> SendToServiceBusAsync(
        DbDataReader reader,
        string customPropertiesTemplate,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[] identities,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        ServiceBusSender sender;
        ServiceBusClient client;

        // Determine if using queue or topic
        var isQueue = !string.IsNullOrEmpty(destination.QueueName);
        var entityName = isQueue ? destination.QueueName! : destination.TopicName!;
        var entityType = isQueue ? "queue" : "topic";

        var authMethod = destination.AuthMethod.ToLowerInvariant();

        switch (authMethod)
        {
            case "connectionstring":
                if (string.IsNullOrEmpty(destination.ConnectionString))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': ConnectionString is required for ConnectionString auth method");

                client = new ServiceBusClient(destination.ConnectionString);
                sender = client.CreateSender(entityName);
                break;

            case "identity":
                if (string.IsNullOrEmpty(destination.ServiceBusNamespace))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': ServiceBusNamespace is required for Identity auth method");
                if (string.IsNullOrEmpty(destination.IdentityName))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': IdentityName is required for Identity auth method");

                var identity = AuthenticationHelper.ResolveIdentity(
                    destination.IdentityName, identities, destination.Name);
                var credential = AuthenticationHelper.CreateCredential(identity);

                var fullyQualifiedNamespace = AuthenticationHelper.FormatNamespace(
                    destination.ServiceBusNamespace, "servicebus.windows.net");

                client = new ServiceBusClient(fullyQualifiedNamespace, credential);
                sender = client.CreateSender(entityName);
                break;

            default:
                throw new NotSupportedException(
                    $"Authentication method '{destination.AuthMethod}' is not supported for Service Bus");
        }

        try
        {
            // Parse custom properties template
            var customProperties = ParseCustomProperties(customPropertiesTemplate, export, source, destination);

            // Parse format
            var format = FormatParser.ParseFormat(export.Format, ExportFormat.Json);

            int rowCount;
            byte[] body;
            string contentType;

            // All formats: Create single message with entire dataset
            if (format == ExportFormat.Parquet)
            {
                // Parquet: Write to temp file and read as binary
                var tempFile = Path.GetTempFileName();
                try
                {
                    rowCount = await _exporter.WriteBlobAsync(reader, tempFile, format, progress, cancellationToken);
                    body = await File.ReadAllBytesAsync(tempFile, cancellationToken);
                    contentType = "application/octet-stream";
                }
                finally
                {
                    if (File.Exists(tempFile))
                    {
                        File.Delete(tempFile);
                    }
                }
            }
            else
            {
                // JSON/YAML: Read all rows into memory and serialize as array
                var rows = new List<Dictionary<string, object?>>();
                var columnNames = new string[reader.FieldCount];
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    columnNames[i] = reader.GetName(i);
                }

                while (await reader.ReadAsync(cancellationToken))
                {
                    var rowData = new Dictionary<string, object?>();
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        rowData[columnNames[i]] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                    }
                    rows.Add(rowData);
                }

                rowCount = rows.Count;

                // Serialize entire array using shared serializer
                var serialized = RowSerializer.SerializeRows(rows, format);
                body = Encoding.UTF8.GetBytes(serialized);
                contentType = RowSerializer.GetContentType(format);
            }

            // Send single message with all data
            var message = new ServiceBusMessage(body)
            {
                ContentType = contentType
            };

            // Add custom properties and map to system properties
            ApplyMessageProperties(message, customProperties);

            await sender.SendMessageAsync(message, cancellationToken);

            progress?.Report(new ExportProgress
            {
                Stage = $"Sent {format} message with {rowCount} rows to Service Bus {entityType}",
                Percentage = 90
            });

            return rowCount;
        }
        finally
        {
            await sender.DisposeAsync();
            await client.DisposeAsync();
        }
    }

    private Dictionary<string, object> ParseCustomProperties(
        string customPropertiesTemplate,
        QueryExport export,
        Source source,
        Destination destination)
    {
        var customProperties = new Dictionary<string, object>();

        if (!string.IsNullOrEmpty(customPropertiesTemplate))
        {
            var renderedProps = RenderTemplate(customPropertiesTemplate, export, source, destination);

            // Parse key=value format (e.g., "sessionId=orders,label=sales")
            var props = renderedProps.Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var prop in props)
            {
                var parts = prop.Split('=', 2);
                if (parts.Length == 2)
                {
                    customProperties[parts[0].Trim()] = parts[1].Trim();
                }
            }
        }

        return customProperties;
    }

    private void ApplyMessageProperties(ServiceBusMessage message, Dictionary<string, object> customProperties)
    {
        // Add all custom properties as application properties
        foreach (var prop in customProperties)
        {
            message.ApplicationProperties[prop.Key] = prop.Value;
        }

        // Map specific keys to system properties
        if (customProperties.TryGetValue("sessionId", out var sessionId))
            message.SessionId = sessionId.ToString();
        if (customProperties.TryGetValue("messageId", out var messageId))
            message.MessageId = messageId.ToString();
        if (customProperties.TryGetValue("correlationId", out var correlationId))
            message.CorrelationId = correlationId.ToString();
        if (customProperties.TryGetValue("subject", out var subject))
            message.Subject = subject.ToString();
        if (customProperties.TryGetValue("replyTo", out var replyTo))
            message.ReplyTo = replyTo.ToString();
        if (customProperties.TryGetValue("partitionKey", out var partitionKey))
            message.PartitionKey = partitionKey.ToString();
    }
}
