using System.Data.Common;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using BlobBridge.Models;
using BlobBridge.Services.Exports;
using BlobBridge.Services.Utilities;
using Parquet;
using YamlDotNet.Serialization;

namespace BlobBridge.Services.Messaging;

/// <summary>The body of one message and how many rows it holds.</summary>
public sealed record MessageBody(byte[] Content, int Rows);

/// <summary>
/// Splits a result into message bodies that stay within a size. Every body is a complete document of the format:
/// a JSON array, a YAML sequence or a Parquet file. A result that fits is one body.
/// </summary>
public static class MessageChunker
{
    public static async IAsyncEnumerable<MessageBody> SplitAsync(
        DbDataReader reader, ExportFormat format, int maxBytes, int maxRows, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray();
        var schema = format == ExportFormat.Parquet ? ParquetTable.Schema(reader) : null;
        var yaml = new SerializerBuilder().Build();

        List<object?[]> rows = [];
        List<string> texts = [];
        var size = 2;
        var any = false;

        while (await reader.ReadAsync(ct))
        {
            var values = RowValues.Read(reader);
            var text = format == ExportFormat.Yaml
                ? yaml.Serialize(new[] { RowValues.ToRow(columns, values.Select(RowValues.ForYaml).ToArray()) })
                : JsonSerializer.Serialize(RowValues.ToRow(columns, values));
            // For Parquet the JSON length is only an estimate: the real size is checked when the file is written.
            var length = Encoding.UTF8.GetByteCount(text) + 1;

            if (rows.Count > 0 && (rows.Count >= maxRows || size + length > maxBytes))
            {
                await foreach (var body in Bodies(rows, texts)) yield return body;
                any = true;
                rows = [];
                texts = [];
                size = 2;
            }
            rows.Add(values);
            texts.Add(text);
            size += length;
        }

        if (rows.Count > 0 || !any)
            await foreach (var body in Bodies(rows, texts)) yield return body;

        async IAsyncEnumerable<MessageBody> Bodies(List<object?[]> batch, List<string> batchTexts)
        {
            var content = schema is null
                ? Encoding.UTF8.GetBytes(format == ExportFormat.Yaml
                    ? batchTexts.Count == 0 ? yaml.Serialize(Array.Empty<object>()) : string.Concat(batchTexts)
                    : "[" + string.Join(",", batchTexts) + "]")
                : await ToParquet(batch);

            if (content.Length <= maxBytes)
            {
                yield return new(content, batch.Count);
                yield break;
            }

            if (batch.Count <= 1)
                throw new InvalidOperationException(
                    $"A message of {content.Length} bytes exceeds the limit of {maxBytes} and cannot be split further: raise maxMessageBytes or select fewer columns.");

            var half = batch.Count / 2;
            await foreach (var body in Bodies(batch.GetRange(0, half), batchTexts.GetRange(0, half))) yield return body;
            await foreach (var body in Bodies(batch.GetRange(half, batch.Count - half), batchTexts.GetRange(half, batchTexts.Count - half))) yield return body;
        }

        async Task<byte[]> ToParquet(List<object?[]> batch)
        {
            using var stream = new MemoryStream();
            await using (var writer = await ParquetWriter.CreateAsync(schema!, stream, cancellationToken: ct))
                if (batch.Count > 0) await ParquetTable.WriteRowGroupAsync(writer, schema!, batch, ct);
            return stream.ToArray();
        }
    }
}
