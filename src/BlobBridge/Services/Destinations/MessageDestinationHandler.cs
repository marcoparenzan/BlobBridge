using System.Data.Common;
using BlobBridge.Models;
using BlobBridge.Services.Messaging;
using BlobBridge.Services.Utilities;

namespace BlobBridge.Services.Destinations;

/// <summary>An open connection to a queue, a topic or a hub.</summary>
public interface IMessageSink : IAsyncDisposable
{
    /// <param name="part">Null when the whole result is one message, otherwise the position starting from 0.</param>
    Task SendAsync(byte[] body, string contentType, IReadOnlyDictionary<string, string> properties, int? part, CancellationToken ct);
}

/// <summary>
/// The destinations that receive messages. The result is one message, or several when it is larger than
/// <c>maxMessageBytes</c>; those carry a <c>batchIndex</c> property. <c>outputName</c> holds message properties.
/// </summary>
public abstract class MessageDestinationHandler : DestinationHandlerBase
{
    /// <summary>The size used when the destination does not set one: below the usual limit of the service.</summary>
    protected abstract int DefaultMaxMessageBytes { get; }

    protected abstract Task<IMessageSink> OpenAsync(Destination destination, Identity[]? identities, CancellationToken ct);

    public override async Task<ExportOutcome> ExportAsync(
        DbDataReader reader,
        string outputName,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[]? identities,
        Dictionary<string, string>? customParameters,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        var properties = ParseProperties(outputName);
        var format = FormatParser.ParseFormat(export.Format, ExportFormat.Json);
        var bodies = MessageChunker.SplitAsync(reader, format,
            destination.MaxMessageBytes ?? DefaultMaxMessageBytes,
            destination.MaxRowsPerMessage ?? int.MaxValue,
            cancellationToken);

        await using var sink = await OpenAsync(destination, identities, cancellationToken);
        var rows = 0;
        var bytes = 0L;
        var sent = 0;
        MessageBody? pending = null;

        // One body is held back, to know whether there is more than one before sending the first.
        await foreach (var body in bodies)
        {
            if (pending is not null) await Send(pending, sent);
            pending = body;
        }
        if (pending is not null) await Send(pending, sent == 0 ? null : sent);

        return new(rows, bytes);

        async Task Send(MessageBody body, int? part)
        {
            await sink.SendAsync(body.Content, RowSerializer.GetContentType(format), properties, part, cancellationToken);
            sent++;
            rows += body.Rows;
            bytes += body.Content.Length;
            progress?.Report(new ExportProgress { Stage = $"Sent {sent} message(s), {rows:N0} rows", Percentage = 60 });
        }
    }

    /// <summary>"key=value,key2=value2", already rendered.</summary>
    internal static Dictionary<string, string> ParseProperties(string? text)
    {
        var properties = new Dictionary<string, string>();
        foreach (var pair in (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2) properties[parts[0].Trim()] = parts[1].Trim();
        }
        return properties;
    }
}
