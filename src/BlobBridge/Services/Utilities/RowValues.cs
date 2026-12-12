using System.Data.Common;
using System.Globalization;

namespace BlobBridge.Services.Utilities;

/// <summary>Reads rows, and turns database values into ones that serialize as text.</summary>
public static class RowValues
{
    public static object?[] Read(DbDataReader reader)
    {
        var values = new object?[reader.FieldCount];
        for (var i = 0; i < values.Length; i++) values[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
        return values;
    }

    public static Dictionary<string, object?> ToRow(IReadOnlyList<string> columns, object?[] values)
    {
        var row = new Dictionary<string, object?>();
        for (var i = 0; i < values.Length; i++) row[columns[i]] = values[i];
        return row;
    }

    /// <summary>YAML has no literal for these types and would write their members instead.</summary>
    public static object? ForYaml(object? value) => value switch
    {
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture),
        DateOnly date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        TimeOnly time => time.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
        TimeSpan span => span.ToString("c"),
        byte[] bytes => Convert.ToBase64String(bytes),
        Guid guid => guid.ToString(),
        decimal number => number.ToString(CultureInfo.InvariantCulture),
        _ => value,
    };
}
