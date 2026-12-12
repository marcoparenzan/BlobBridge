using Azure.Messaging.ServiceBus;
using BlobBridge.Models;
using BlobBridge.Services.Utilities;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to Azure Service Bus (queues and topics)
/// </summary>
public class ServiceBusHandler : MessageDestinationHandler
{
    public override string[] SupportedTypes => new[] { "servicebus", "azureservicebus" };

    // The limit of a message is 256 KB in the Standard tier; Premium allows more (set maxMessageBytes).
    protected override int DefaultMaxMessageBytes => 200_000;

    protected override Task<IMessageSink> OpenAsync(Destination destination, Identity[]? identities, CancellationToken ct)
    {
        var client = AuthenticationHelper.IsTokenMethod(destination.AuthMethod)
            ? new ServiceBusClient(
                AuthenticationHelper.FormatNamespace(destination.ServiceBusNamespace!, "servicebus.windows.net"),
                AuthenticationHelper.CredentialFor(destination, identities))
            : new ServiceBusClient(destination.ConnectionString);
        var entity = string.IsNullOrEmpty(destination.QueueName) ? destination.TopicName! : destination.QueueName;
        return Task.FromResult<IMessageSink>(new Sink(client, client.CreateSender(entity)));
    }

    private sealed class Sink(ServiceBusClient client, ServiceBusSender sender) : IMessageSink
    {
        public Task SendAsync(byte[] body, string contentType, IReadOnlyDictionary<string, string> properties, int? part, CancellationToken ct) =>
            sender.SendMessageAsync(Message(body, contentType, properties, part), ct);

        public async ValueTask DisposeAsync()
        {
            await sender.DisposeAsync();
            await client.DisposeAsync();
        }
    }

    internal static ServiceBusMessage Message(byte[] body, string contentType, IReadOnlyDictionary<string, string> properties, int? part)
    {
        var message = new ServiceBusMessage(body) { ContentType = contentType };
        foreach (var property in properties) message.ApplicationProperties[property.Key] = property.Value;
        if (part is not null) message.ApplicationProperties["batchIndex"] = part.Value;

        // Some keys are also system properties.
        if (properties.TryGetValue("sessionId", out var sessionId)) message.SessionId = sessionId;
        // Duplicate detection would drop the following parts if they shared the id.
        if (properties.TryGetValue("messageId", out var messageId)) message.MessageId = part is null ? messageId : $"{messageId}-{part}";
        if (properties.TryGetValue("correlationId", out var correlationId)) message.CorrelationId = correlationId;
        if (properties.TryGetValue("subject", out var subject)) message.Subject = subject;
        if (properties.TryGetValue("replyTo", out var replyTo)) message.ReplyTo = replyTo;
        if (properties.TryGetValue("partitionKey", out var partitionKey)) message.PartitionKey = partitionKey;
        return message;
    }
}
