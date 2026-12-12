using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;
using BlobBridge.Models;
using BlobBridge.Services.Utilities;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to Azure Event Hubs
/// </summary>
public class EventHubHandler : MessageDestinationHandler
{
    public override string[] SupportedTypes => new[] { "eventhub", "azureeventhub" };

    // The limit of an event is 1 MB.
    protected override int DefaultMaxMessageBytes => 900_000;

    protected override Task<IMessageSink> OpenAsync(Destination destination, Identity[]? identities, CancellationToken ct)
    {
        var producer = AuthenticationHelper.IsTokenMethod(destination.AuthMethod)
            ? new EventHubProducerClient(
                AuthenticationHelper.FormatNamespace(destination.EventHubNamespace!, "servicebus.windows.net"),
                destination.EventHubName, AuthenticationHelper.CredentialFor(destination, identities))
            : new EventHubProducerClient(destination.ConnectionString, destination.EventHubName);
        return Task.FromResult<IMessageSink>(new Sink(producer));
    }

    private sealed class Sink(EventHubProducerClient producer) : IMessageSink
    {
        public async Task SendAsync(byte[] body, string contentType, IReadOnlyDictionary<string, string> properties, int? part, CancellationToken ct)
        {
            var eventData = new EventData(body) { ContentType = contentType };
            foreach (var property in properties) eventData.Properties[property.Key] = property.Value;
            if (part is not null) eventData.Properties["batchIndex"] = part.Value;
            await producer.SendAsync(new[] { eventData }, ct);
        }

        public ValueTask DisposeAsync() => producer.DisposeAsync();
    }
}
