using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;
using BlobBridge.Models;
using BlobBridge.Services.Exports;
using BlobBridge.Services.Utilities;
using System.Data.Common;
using System.Text;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to Azure Event Hubs for real-time event streaming
/// </summary>
public class EventHubHandler : DestinationHandlerBase
{
    private readonly SqlExportService _exporter;

    public override string[] SupportedTypes => new[] { "eventhub", "azureeventhub" };

    public EventHubHandler(SqlExportService exporter)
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
        progress?.Report(new ExportProgress { Stage = "Sending to Event Hub", Percentage = 40 });

        return await SendToEventHubAsync(
            reader, outputName, destination, export, source, identities, progress, cancellationToken);
    }

    private async Task<int> SendToEventHubAsync(
        DbDataReader reader,
        string customPropertiesTemplate,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[] identities,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        EventHubProducerClient producerClient;
        var authMethod = destination.AuthMethod.ToLowerInvariant();

        switch (authMethod)
        {
            case "connectionstring":
                if (string.IsNullOrEmpty(destination.ConnectionString))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': ConnectionString is required for ConnectionString auth method");

                producerClient = new EventHubProducerClient(destination.ConnectionString, destination.EventHubName);
                break;

            case "identity":
                if (string.IsNullOrEmpty(destination.EventHubNamespace))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': EventHubNamespace is required for Identity auth method");
                if (string.IsNullOrEmpty(destination.IdentityName))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': IdentityName is required for Identity auth method");

                var identity = AuthenticationHelper.ResolveIdentity(
                    destination.IdentityName, identities, destination.Name);
                var credential = AuthenticationHelper.CreateCredential(identity);

                var fullyQualifiedNamespace = AuthenticationHelper.FormatNamespace(
                    destination.EventHubNamespace, "servicebus.windows.net");

                producerClient = new EventHubProducerClient(
                    fullyQualifiedNamespace, destination.EventHubName, credential);
                break;

            default:
                throw new NotSupportedException(
                    $"Authentication method '{destination.AuthMethod}' is not supported for Event Hub");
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

            // All formats: Create single event with entire dataset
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

            // Send single event with all data
            var eventData = new EventData(body)
            {
                ContentType = contentType
            };

            // Add custom properties
            foreach (var prop in customProperties)
            {
                eventData.Properties[prop.Key] = prop.Value;
            }

            await producerClient.SendAsync(new[] { eventData }, cancellationToken);

            progress?.Report(new ExportProgress
            {
                Stage = $"Sent {format} event with {rowCount} rows to Event Hub",
                Percentage = 90
            });

            return rowCount;
        }
        finally
        {
            await producerClient.DisposeAsync();
        }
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

            // Parse key=value format (e.g., "partitionKey=orders,type=daily")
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
