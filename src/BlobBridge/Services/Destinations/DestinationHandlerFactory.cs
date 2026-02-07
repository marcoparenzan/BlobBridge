using BlobBridge.Models;
using BlobBridge.Services.Exports;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Factory for creating appropriate destination handlers based on destination type
/// </summary>
public class DestinationHandlerFactory
{
    private readonly List<IDestinationHandler> _handlers;

    public DestinationHandlerFactory(SqlExportService exporter)
    {
        _handlers = new List<IDestinationHandler>
        {
            new BlobStorageHandler(exporter),
            new DataLakeHandler(exporter),
            new EventHubHandler(exporter),
            new ServiceBusHandler(exporter),
            new RabbitMQHandler(exporter)
        };
    }

    /// <summary>
    /// Gets the appropriate handler for the specified destination type
    /// </summary>
    public IDestinationHandler GetHandler(string destinationType)
    {
        var handler = _handlers.FirstOrDefault(h => h.SupportsDestination(destinationType));

        if (handler == null)
        {
            throw new NotSupportedException(
                $"Destination type '{destinationType}' is not supported. " +
                $"Supported types: AzureBlobStorage, AzureDataLake, EventHub, ServiceBus, RabbitMQ");
        }

        return handler;
    }

    /// <summary>
    /// Checks if a destination type is supported
    /// </summary>
    public bool IsSupported(string destinationType)
    {
        return _handlers.Any(h => h.SupportsDestination(destinationType));
    }
}
