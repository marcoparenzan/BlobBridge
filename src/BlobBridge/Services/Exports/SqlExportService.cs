using Microsoft.Data.SqlClient;
using Npgsql;
using Parquet;
using Parquet.Schema;
using BlobBridge.Models;
using BlobBridge.Services.Destinations;
using BlobBridge.Services.Utilities;
using System.Data.Common;
using System.Text.Json;
using YamlDotNet.Serialization;
using DataColumn = Parquet.Data.DataColumn;

namespace BlobBridge.Services.Exports;

public class SqlExportService
{
    private readonly int _batchSize;

    public SqlExportService(int batchSize = 1000)
    {
        _batchSize = batchSize;
    }

    private DbConnection CreateConnection(Source source)
    {
        var sourceType = source.Type.ToLowerInvariant();

        return sourceType switch
        {
            "sqlserver" => new SqlConnection(source.ConnectionString),
            "postgresql" => new NpgsqlConnection(source.ConnectionString),
            _ => throw new NotSupportedException($"Database type '{source.Type}' is not supported. Supported types: SqlServer, PostgreSql")
        };
    }

    public async Task<SqlExportResult> ExecuteAsync(
        QueryExport export,
        Source source,
        Destination destination,
        Identity[] identities = null,
        Dictionary<string, string>? customParameters = null,
        IProgress<ExportProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // Render output name template
        var outputName = TemplateRenderer.Render(export.OutputName, export, source, destination, customParameters);

        var result = new SqlExportResult
        {
            BlobName = outputName,
            SourceName = source.Name,
            DestinationName = destination.Name,
            StartTime = DateTime.UtcNow
        };

        try
        {
            // Build the SQL query
            var tableName = !string.IsNullOrEmpty(export.TableName)
                ? TemplateRenderer.Render(export.TableName, export, source, destination, customParameters)
                : string.Empty;

            var query = !string.IsNullOrEmpty(export.Query)
                ? export.Query
                : $"SELECT * FROM {tableName}";

            // Render query template
            query = TemplateRenderer.Render(query, export, source, destination, customParameters);

            var sourceType = source.Type.ToLowerInvariant();
            var dbTypeName = sourceType switch
            {
                "sqlserver" => "SQL Server",
                "postgresql" => "PostgreSQL",
                _ => source.Type
            };

            progress?.Report(new ExportProgress { Stage = $"Connecting to {dbTypeName}", Percentage = 5 });

            // Execute query and get data reader
            await using var connection = CreateConnection(source);
            await connection.OpenAsync(cancellationToken);

            progress?.Report(new ExportProgress { Stage = "Executing query", Percentage = 20 });

            await using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 300;

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            // Create factory and get appropriate handler
            var factory = new DestinationHandlerFactory(this);
            var handler = factory.GetHandler(destination.Type);

            // Delegate to handler
            result.RowsProcessed = await handler.ExportAsync(
                reader, outputName, destination, export, source, identities, customParameters, progress, cancellationToken);

            progress?.Report(new ExportProgress { Stage = "Completed", Percentage = 100 });

            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
        }
        finally
        {
            result.EndTime = DateTime.UtcNow;
        }

        return result;
    }

    /// <summary>
    /// Public method to write data from a DbDataReader to a file in the specified format
    /// Used by storage destination handlers (Blob, Data Lake)
    /// </summary>
    public async Task<int> WriteBlobAsync(
        DbDataReader reader,
        string filePath,
        ExportFormat format,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        return format switch
        {
            ExportFormat.Parquet => await WriteParquetFileAsync(reader, filePath, progress, cancellationToken),
            ExportFormat.Json => await WriteJsonFileAsync(reader, filePath, progress, cancellationToken),
            ExportFormat.Yaml => await WriteYamlFileAsync(reader, filePath, progress, cancellationToken),
            _ => throw new NotSupportedException($"Format {format} is not supported")
        };
    }

    private async Task<int> WriteParquetFileAsync(
        DbDataReader reader,
        string filePath,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        var schema = BuildParquetSchema(reader);
        var totalRows = 0;

        using (var fileStream = File.Create(filePath))
        {
            using (var parquetWriter = await ParquetWriter.CreateAsync(schema, fileStream))
            {
                parquetWriter.CompressionMethod = CompressionMethod.Snappy;

                // Write data in batches
                while (true)
                {
                    var (columns, rowCount) = await ReadBatchAsync(reader, schema, _batchSize, cancellationToken);
                    if (rowCount == 0)
                        break;

                    using (var groupWriter = parquetWriter.CreateRowGroup())
                    {
                        for (int i = 0; i < columns.Count; i++)
                        {
                            await groupWriter.WriteColumnAsync(new DataColumn((DataField)schema.Fields[i], columns[i]));
                        }
                    }

                    totalRows += rowCount;

                    // Report progress periodically
                    if (totalRows % (_batchSize * 10) == 0 && progress != null)
                    {
                        progress.Report(new ExportProgress
                        {
                            Stage = $"Processed {totalRows:N0} rows",
                            Percentage = 40
                        });
                    }
                }
            }
        }

        return totalRows;
    }

    private async Task<int> WriteJsonFileAsync(
        DbDataReader reader,
        string filePath,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        var totalRows = 0;
        var rows = new List<Dictionary<string, object?>>();

        // Read all data into memory (JSON requires full dataset)
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var columnName = reader.GetName(i);
                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                // Convert certain types to JSON-friendly formats
                row[columnName] = ConvertToJsonFriendly(value);
            }
            rows.Add(row);
            totalRows++;

            // Report progress periodically
            if (totalRows % (_batchSize * 10) == 0 && progress != null)
            {
                progress.Report(new ExportProgress
                {
                    Stage = $"Processed {totalRows:N0} rows",
                    Percentage = 50
                });
            }
        }

        // Write to JSON file
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        await using var fileStream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(fileStream, rows, options, cancellationToken);

        return totalRows;
    }

    private async Task<int> WriteYamlFileAsync(
        DbDataReader reader,
        string filePath,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken)
    {
        var totalRows = 0;
        var rows = new List<Dictionary<string, object?>>();

        // Read all data into memory (YAML requires full dataset)
        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var columnName = reader.GetName(i);
                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                // Convert certain types to YAML-friendly formats
                row[columnName] = ConvertToYamlFriendly(value);
            }
            rows.Add(row);
            totalRows++;

            // Report progress periodically
            if (totalRows % (_batchSize * 10) == 0 && progress != null)
            {
                progress.Report(new ExportProgress
                {
                    Stage = $"Processed {totalRows:N0} rows",
                    Percentage = 50
                });
            }
        }

        // Write to YAML file
        var serializer = new SerializerBuilder()
            .Build();

        await using var fileStream = File.Create(filePath);
        await using var writer = new StreamWriter(fileStream);
        var yaml = serializer.Serialize(rows);
        await writer.WriteAsync(yaml);

        return totalRows;
    }

    private object? ConvertToJsonFriendly(object? value)
    {
        if (value == null || value == DBNull.Value)
            return null;

        return value switch
        {
            DateTime dt => dt.ToString("O"), // ISO 8601 format
            DateTimeOffset dto => dto.ToString("O"),
            byte[] bytes => Convert.ToBase64String(bytes),
            Guid guid => guid.ToString(),
            decimal dec => dec, // JSON supports decimal
            _ => value
        };
    }

    private object? ConvertToYamlFriendly(object? value)
    {
        if (value == null || value == DBNull.Value)
            return null;

        return value switch
        {
            DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss"),
            DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm:ss zzz"),
            byte[] bytes => Convert.ToBase64String(bytes),
            Guid guid => guid.ToString(),
            decimal dec => dec.ToString(),
            _ => value
        };
    }

    private ParquetSchema BuildParquetSchema(DbDataReader reader)
    {
        var fields = new List<DataField>();

        for (int i = 0; i < reader.FieldCount; i++)
        {
            var columnName = reader.GetName(i);
            var columnType = reader.GetFieldType(i);
            var sqlType = reader.GetDataTypeName(i);

            var dataField = MapToParquetField(columnName, columnType, sqlType);
            fields.Add(dataField);
        }

        return new ParquetSchema(fields);
    }

    private DataField MapToParquetField(string columnName, Type dotNetType, string sqlType)
    {
        // Handle nullable types
        var isNullable = !dotNetType.IsValueType || Nullable.GetUnderlyingType(dotNetType) != null;
        var underlyingType = Nullable.GetUnderlyingType(dotNetType) ?? dotNetType;

        return underlyingType.Name switch
        {
            nameof(Boolean) => new DataField<bool>(columnName, isNullable),
            nameof(Byte) => new DataField<byte>(columnName, isNullable),
            nameof(Int16) => new DataField<short>(columnName, isNullable),
            nameof(Int32) => new DataField<int>(columnName, isNullable),
            nameof(Int64) => new DataField<long>(columnName, isNullable),
            nameof(Single) => new DataField<float>(columnName, isNullable),
            nameof(Double) => new DataField<double>(columnName, isNullable),
            nameof(Decimal) => new DataField<decimal>(columnName, isNullable),
            nameof(DateTime) => new DataField<DateTime>(columnName, isNullable),
            nameof(DateTimeOffset) => new DataField<DateTimeOffset>(columnName, isNullable),
            nameof(Guid) => new DataField<Guid>(columnName, isNullable),
            nameof(String) => new DataField<string>(columnName, isNullable),
            "Byte[]" => new DataField<byte[]>(columnName, isNullable),
            _ => new DataField<string>(columnName, true) // Default to string for unknown types
        };
    }

    private async Task<(List<Array> columns, int rowCount)> ReadBatchAsync(
        DbDataReader reader,
        ParquetSchema schema,
        int batchSize,
        CancellationToken cancellationToken)
    {
        var columnData = new List<List<object?>>();

        // Initialize lists for each column
        for (int i = 0; i < schema.Fields.Count; i++)
        {
            columnData.Add(new List<object?>());
        }

        var rowCount = 0;

        // Read rows
        while (rowCount < batchSize && await reader.ReadAsync(cancellationToken))
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                var value = reader.IsDBNull(i) ? null : reader.GetValue(i);

                // Convert value if needed
                var field = (DataField)schema.Fields[i];
                var convertedValue = ConvertValue(value, field.ClrType);

                columnData[i].Add(convertedValue);
            }

            rowCount++;
        }

        // Convert lists to arrays
        var columns = new List<Array>();
        for (int i = 0; i < schema.Fields.Count; i++)
        {
            var field = (DataField)schema.Fields[i];
            var array = Array.CreateInstance(field.ClrType, rowCount);

            for (int j = 0; j < rowCount; j++)
            {
                array.SetValue(columnData[i][j], j);
            }

            columns.Add(array);
        }

        return (columns, rowCount);
    }

    private object? ConvertValue(object? value, Type targetType)
    {
        if (value == null || value == DBNull.Value)
            return null;

        var valueType = value.GetType();
        if (targetType.IsAssignableFrom(valueType))
            return value;

        // Handle common conversions
        try
        {
            if (targetType == typeof(string))
                return value.ToString();

            if (targetType == typeof(DateTime) && value is DateTimeOffset dto)
                return dto.DateTime;

            if (targetType == typeof(DateTimeOffset) && value is DateTime dt)
                return new DateTimeOffset(dt);

            return Convert.ChangeType(value, targetType);
        }
        catch
        {
            return value.ToString(); // Fallback to string
        }
    }
}
