using System.Data.Common;
using System.Globalization;
using Parquet;
using Parquet.Schema;

namespace BlobBridge.Services.Exports;

/// <summary>
/// Database rows as Parquet. Every column is optional, so that a NULL stays a NULL and never becomes 0 or false.
/// </summary>
public static class ParquetTable
{
    public static ParquetSchema Schema(DbDataReader reader) =>
        new(Enumerable.Range(0, reader.FieldCount).Select(i => (Field)Column(reader.GetName(i), reader.GetFieldType(i))).ToList());

    private static DataField Column(string name, Type type) => (Nullable.GetUnderlyingType(type) ?? type) switch
    {
        var t when t == typeof(bool) => new DataField<bool>(name, true),
        var t when t == typeof(byte) => new DataField<byte>(name, true),
        var t when t == typeof(short) => new DataField<short>(name, true),
        var t when t == typeof(int) => new DataField<int>(name, true),
        var t when t == typeof(long) => new DataField<long>(name, true),
        var t when t == typeof(float) => new DataField<float>(name, true),
        var t when t == typeof(double) => new DataField<double>(name, true),
        var t when t == typeof(decimal) => new DataField<decimal>(name, true),
        // DATE, TIMESTAMP and timestamps with an offset (written as UTC).
        var t when t == typeof(DateTime) || t == typeof(DateOnly) || t == typeof(DateTimeOffset) => new DataField<DateTime>(name, true),
        var t when t == typeof(Guid) => new DataField<Guid>(name, true),
        var t when t == typeof(byte[]) => new DataField<byte[]>(name, true),
        _ => new DataField<string>(name, true),
    };

    /// <summary>Appends one row group.</summary>
    public static async Task WriteRowGroupAsync(ParquetWriter writer, ParquetSchema schema, IReadOnlyList<object?[]> rows, CancellationToken ct)
    {
        using var group = writer.CreateRowGroup();
        var fields = schema.DataFields;
        for (var column = 0; column < fields.Length; column++)
        {
            var field = fields[column];
            var type = field.ClrType;
            if (type == typeof(bool)) await Values<bool>(value => (bool)value);
            else if (type == typeof(byte)) await Values<byte>(value => (byte)value);
            else if (type == typeof(short)) await Values<short>(value => (short)value);
            else if (type == typeof(int)) await Values<int>(value => (int)value);
            else if (type == typeof(long)) await Values<long>(value => (long)value);
            else if (type == typeof(float)) await Values<float>(value => (float)value);
            else if (type == typeof(double)) await Values<double>(value => (double)value);
            else if (type == typeof(decimal)) await Values<decimal>(value => (decimal)value);
            else if (type == typeof(Guid)) await Values<Guid>(value => (Guid)value);
            else if (type == typeof(DateTime)) await Values<DateTime>(value => value switch
            {
                DateTimeOffset offset => offset.UtcDateTime,
                DateOnly date => date.ToDateTime(TimeOnly.MinValue),
                _ => (DateTime)value,
            });
            // ClrType of a text or binary field is the memory type, not string or byte[].
            else if (type == typeof(ReadOnlyMemory<byte>)) await group.WriteAsync(field, rows.Select(r => (byte[])r[column]!).ToArray());
            else await group.WriteAsync(field, rows.Select(r => r[column] is { } value ? Convert.ToString(value, CultureInfo.InvariantCulture)! : null!).ToArray());

            async Task Values<T>(Func<object, T> convert) where T : struct =>
                await group.WriteAsync<T>(field, new ReadOnlyMemory<T?>(rows.Select(r => r[column] is { } value ? convert(value) : (T?)null).ToArray()), null, null, ct);
        }
    }
}
