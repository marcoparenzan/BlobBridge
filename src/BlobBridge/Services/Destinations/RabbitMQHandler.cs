using RabbitMQ.Client;
using BlobBridge.Models;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to RabbitMQ
/// </summary>
public class RabbitMQHandler : MessageDestinationHandler
{
    public override string[] SupportedTypes => new[] { "rabbitmq", "amqp" };

    // Recent brokers refuse messages above 16 MB by default.
    protected override int DefaultMaxMessageBytes => 8_000_000;

    protected override async Task<IMessageSink> OpenAsync(Destination destination, Identity[]? identities, CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = destination.RabbitMQHost ?? "localhost",
            Port = destination.RabbitMQPort ?? 5672,
            VirtualHost = destination.RabbitMQVirtualHost ?? "/",
            UserName = destination.RabbitMQUsername ?? "guest",
            Password = destination.RabbitMQPassword ?? "guest"
        };
        if (destination.RabbitMQUseSsl == true)
            factory.Ssl = new SslOption { Enabled = true, ServerName = destination.RabbitMQHost ?? "localhost" };

        var connection = await factory.CreateConnectionAsync(ct);
        try
        {
            // With confirmations a publish completes only when the broker has taken the message.
            var channel = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);
            if (!string.IsNullOrEmpty(destination.RabbitMQQueueName))
                await channel.QueueDeclareAsync(
                    queue: destination.RabbitMQQueueName,
                    durable: destination.RabbitMQDurable ?? true,
                    exclusive: destination.RabbitMQExclusive ?? false,
                    autoDelete: destination.RabbitMQAutoDelete ?? false,
                    arguments: null,
                    cancellationToken: ct);
            return new Sink(connection, channel, destination);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private sealed class Sink(IConnection connection, IChannel channel, Destination destination) : IMessageSink
    {
        public async Task SendAsync(byte[] body, string contentType, IReadOnlyDictionary<string, string> properties, int? part, CancellationToken ct)
        {
            var headers = properties.Where(p => p.Key is not ("routingKey" or "exchange")).ToDictionary(p => p.Key, p => (object?)p.Value);
            if (part is not null) headers["batchIndex"] = part.Value;
            var basic = new BasicProperties { Persistent = destination.RabbitMQPersistent ?? true, ContentType = contentType };
            if (headers.Count > 0) basic.Headers = headers;

            await channel.BasicPublishAsync(
                exchange: properties.GetValueOrDefault("exchange") ?? destination.RabbitMQExchange ?? "",
                routingKey: properties.GetValueOrDefault("routingKey") ?? destination.RabbitMQQueueName ?? "",
                mandatory: false,
                basicProperties: basic,
                body: body,
                cancellationToken: ct);
        }

        public async ValueTask DisposeAsync()
        {
            await channel.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
