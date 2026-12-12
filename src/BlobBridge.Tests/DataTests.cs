using System.Data;
using System.Text;
using System.Text.Json;
using BlobBridge.Models;
using BlobBridge.Services.Exports;
using BlobBridge.Services.Messaging;
using BlobBridge.Services.Utilities;
using Parquet;

namespace BlobBridge.Tests;

public class DataTests
{
    private static DataTable Table(int rows)
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        for (var i = 1; i <= rows; i++) table.Rows.Add(i, $"name-{i}");
        return table;
    }

    private static async Task<List<MessageBody>> Split(DataTable table, ExportFormat format, int maxBytes = 100_000, int maxRows = int.MaxValue)
    {
        using var reader = table.CreateDataReader();
        List<MessageBody> bodies = [];
        await foreach (var body in MessageChunker.SplitAsync(reader, format, maxBytes, maxRows)) bodies.Add(body);
        return bodies;
    }

    private static async Task<object?[]> Column<T>(ParquetRowGroupReader group, Parquet.Schema.DataField field) where T : struct
    {
        var values = new T?[(int)group.RowCount];
        await group.ReadAsync<T>(field, values.AsMemory());
        return values.Select(v => (object?)v).ToArray();
    }

    [Fact]
    public async Task Parquet_keeps_nulls()
    {
        var table = new DataTable();
        table.Columns.Add("i", typeof(int));
        table.Columns.Add("l", typeof(long));
        table.Columns.Add("b", typeof(bool));
        table.Columns.Add("d", typeof(decimal));
        table.Columns.Add("t", typeof(DateTime));
        table.Columns.Add("o", typeof(DateTimeOffset));
        table.Columns.Add("g", typeof(Guid));
        table.Columns.Add("s", typeof(string));
        table.Columns.Add("y", typeof(byte[]));
        table.Columns.Add("span", typeof(TimeSpan));
        var guid = Guid.NewGuid();
        var when = new DateTime(2026, 12, 12, 10, 30, 0);
        table.Rows.Add(1, 2L, true, 10.5m, when, new DateTimeOffset(when, TimeSpan.FromHours(1)), guid, "a", new byte[] { 1, 2 }, TimeSpan.FromHours(10.5));
        table.Rows.Add([DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value]);

        using var stream = new MemoryStream((await Split(table, ExportFormat.Parquet)).Single().Content);
        await using var parquet = await ParquetReader.CreateAsync(stream);
        using var group = parquet.OpenRowGroupReader(0);
        var fields = parquet.Schema.DataFields;

        Assert.Equal([1, null], await Column<int>(group, fields[0]));
        Assert.Equal([2L, null], await Column<long>(group, fields[1]));
        Assert.Equal([true, null], await Column<bool>(group, fields[2]));
        Assert.Equal([10.5m, null], await Column<decimal>(group, fields[3]));
        Assert.Equal([when, null], await Column<DateTime>(group, fields[4]));
        Assert.Equal([when.AddHours(-1), null], await Column<DateTime>(group, fields[5]));
        Assert.Equal([guid, null], await Column<Guid>(group, fields[6]));
        var texts = new string?[2];
        await group.ReadAsync(fields[7], texts.AsMemory());
        Assert.Equal("a", texts[0]);
        Assert.Null(texts[1]);
        var binary = new byte[]?[2];
        await group.ReadAsync(fields[8], binary.AsMemory());
        Assert.Equal(new byte[] { 1, 2 }, binary[0]);
        Assert.Null(binary[1]);
    }

    [Fact]
    public async Task A_small_result_is_one_message_with_the_column_names()
    {
        var body = (await Split(Table(3), ExportFormat.Json)).Single();

        Assert.Equal(3, body.Rows);
        Assert.Equal("""[{"Id":1,"Name":"name-1"},{"Id":2,"Name":"name-2"},{"Id":3,"Name":"name-3"}]""", Encoding.UTF8.GetString(body.Content));
    }

    [Theory]
    [InlineData(ExportFormat.Json)]
    [InlineData(ExportFormat.Yaml)]
    [InlineData(ExportFormat.Parquet)]
    public async Task A_large_result_is_split_within_the_limit(ExportFormat format)
    {
        var bodies = await Split(Table(500), format, maxBytes: 2_000);

        Assert.True(bodies.Count > 1);
        Assert.All(bodies, body => Assert.InRange(body.Content.Length, 1, 2_000));
        Assert.Equal(500, bodies.Sum(body => body.Rows));
    }

    [Fact]
    public async Task Rows_per_message_can_be_limited()
    {
        var bodies = await Split(Table(5), ExportFormat.Json, maxRows: 2);

        Assert.Equal([2, 2, 1], bodies.Select(b => b.Rows));
        Assert.Equal(5, bodies.Sum(b => JsonDocument.Parse(b.Content).RootElement.GetArrayLength()));
    }

    [Fact]
    public async Task An_empty_result_is_one_empty_document()
    {
        Assert.Equal("[]", Encoding.UTF8.GetString((await Split(Table(0), ExportFormat.Json)).Single().Content));
    }

    [Fact]
    public async Task A_row_that_cannot_fit_is_an_error()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Split(Table(1), ExportFormat.Json, maxBytes: 5));
        Assert.Contains("maxMessageBytes", error.Message);
    }

    [Fact]
    public async Task Row_groups_hold_every_row()
    {
        using var reader = Table(7).CreateDataReader();
        using var stream = new MemoryStream();
        var schema = ParquetTable.Schema(reader);
        await using (var writer = await ParquetWriter.CreateAsync(schema, stream))
        {
            List<object?[]> rows = [];
            while (await reader.ReadAsync()) rows.Add(RowValues.Read(reader));
            await ParquetTable.WriteRowGroupAsync(writer, schema, rows.Take(4).ToList(), default);
            await ParquetTable.WriteRowGroupAsync(writer, schema, rows.Skip(4).ToList(), default);
        }

        stream.Position = 0;
        await using var parquet = await ParquetReader.CreateAsync(stream);
        Assert.Equal(2, parquet.RowGroupCount);
    }
}
