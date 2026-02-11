using RabbitMQ.Client;
using BlobBridge.Models;
using BlobBridge.Services.Utilities;
using System.Data.Common;
using System.Text;
using BlobBridge.Services.Exports;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to RabbitMQ for message-based integration
/// </summary>
public class RabbitMQHandler : DestinationHandlerBase
{
    private readonly SqlExportService _exporter;

    public override string[] SupportedTypes => new[] { "rabbitmq", "amqp" };

    public RabbitMQHandler(SqlExportService exporter)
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
        progress?.Report(new ExportProgress { Stage = "Sending to RabbitMQ", Percentage = 40 });

        return await SendToRabbitMQAsync(
            reader, outputName, destination, export, source, progress, cancellationToken);
    }

    private async Task<int> SendToRabbitMQAsync(
        DbDataReader reader,
        string customPropertiesTemplate,
        Destination destination,
        QueryExport export,
        Source source,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        // Parse custom properties (headers, routing key, etc.)
        var customProperties = ParseCustomProperties(customPropertiesTemplate, export, source, destination);

        // Create RabbitMQ connection
        var factory = new ConnectionFactory
        {
            HostName = destination.RabbitMQHost ?? "localhost",
            Port = destination.RabbitMQPort ?? 5672,
            VirtualHost = destination.RabbitMQVirtualHost ?? "/",
            UserName = destination.RabbitMQUsername ?? "guest",
            Password = destination.RabbitMQPassword ?? "guest"
        };

        // Configure SSL if enabled
        if (destination.RabbitMQUseSsl == true)
        {
            factory.Ssl = new SslOption
            {
                Enabled = true,
                ServerName = destination.RabbitMQHost
            };
        }

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        // Declare queue if queue name is provided
        if (!string.IsNullOrEmpty(destination.RabbitMQQueueName))
        {
            var durable = destination.RabbitMQDurable ?? true;
            var exclusive = destination.RabbitMQExclusive ?? false;
            var autoDelete = destination.RabbitMQAutoDelete ?? false;

            await channel.QueueDeclareAsync(
                queue: destination.RabbitMQQueueName,
                durable: durable,
                exclusive: exclusive,
                autoDelete: autoDelete,
                arguments: null,
                cancellationToken: cancellationToken
            );
        }

        // Get routing key and exchange
        var routingKey = customProperties.TryGetValue("routingKey", out var rk)
            ? rk
            : destination.RabbitMQQueueName ?? "";

        var exchange = customProperties.TryGetValue("exchange", out var ex)
            ? ex
            : destination.RabbitMQExchange ?? "";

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
        var basicProperties = new BasicProperties
        {
            Persistent = destination.RabbitMQPersistent ?? true,
            ContentType = contentType
        };

        // Add custom headers
        if (customProperties.Count > 0)
        {
            basicProperties.Headers = new Dictionary<string, object?>();
            foreach (var prop in customProperties)
            {
                if (prop.Key != "routingKey" && prop.Key != "exchange")
                {
                    basicProperties.Headers[prop.Key] = prop.Value;
                }
            }
        }

        await channel.BasicPublishAsync(
            exchange: exchange,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: basicProperties,
            body: body,
            cancellationToken: cancellationToken
        );

        progress?.Report(new ExportProgress
        {
            Stage = $"Sent {format} message with {rowCount} rows to RabbitMQ",
            Percentage = 90
        });

        return rowCount;
    }

    private Dictionary<string, string> ParseCustomProperties(
        string customPropertiesTemplate,
        QueryExport export,
        Source source,
        Destination destination)
    {
        var customProperties = new Dictionary<string, string>();

        if (!string.IsNullOrEmpty(customPropertiesTemplate))
        {
            var renderedProps = RenderTemplate(customPropertiesTemplate, export, source, destination);

            // Parse key=value format (e.g., "routingKey=orders,exchange=events,priority=high")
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
}
