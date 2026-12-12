using Azure.Core;
using Microsoft.Data.SqlClient;
using Npgsql;
using Parquet;
using BlobBridge.Models;
using BlobBridge.Services.Destinations;
using BlobBridge.Services.Utilities;
using System.Data.Common;
using System.Text.Json;
using YamlDotNet.Serialization;

namespace BlobBridge.Services.Exports;

public class SqlExportService
{
    private readonly int _batchSize;

    public SqlExportService(int batchSize = 1000)
    {
        _batchSize = batchSize;
    }

    private static async Task<DbConnection> CreateConnectionAsync(Source source, Identity[]? identities, CancellationToken ct)
    {
        // With an identity the server receives a Microsoft Entra token instead of a password.
        async Task<string> Token(string scope)
        {
            var identity = AuthenticationHelper.ResolveIdentity(source.IdentityName, identities, source.Name);
            var token = await AuthenticationHelper.CreateCredential(identity).GetTokenAsync(new TokenRequestContext([scope]), ct);
            return token.Token;
        }

        var useIdentity = !string.IsNullOrEmpty(source.IdentityName);
        switch (source.Type.ToLowerInvariant())
        {
            case "sqlserver":
                var sql = new SqlConnection(source.ConnectionString);
                if (useIdentity) sql.AccessToken = await Token("https://database.windows.net/.default");
                return sql;
            case "postgresql":
                var builder = new NpgsqlConnectionStringBuilder(source.ConnectionString);
                if (useIdentity) builder.Password = await Token("https://ossrdbms-aad.database.windows.net/.default");
                return new NpgsqlConnection(builder.ConnectionString);
            default:
                throw new NotSupportedException($"Database type '{source.Type}' is not supported. Supported types: SqlServer, PostgreSql");
        }
    }

    public async Task<SqlExportResult> ExecuteAsync(
        QueryExport export,
        Source source,
        Destination destination,
        Identity[]? identities = null,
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
            await using var connection = await CreateConnectionAsync(source, identities, cancellationToken);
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
            var outcome = await handler.ExportAsync(
                reader, outputName, destination, export, source, identities, customParameters, progress, cancellationToken);
            result.RowsProcessed = outcome.Rows;
            result.FileSize = outcome.Bytes;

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
        var schema = ParquetTable.Schema(reader);
        var totalRows = 0;

        await using var fileStream = File.Create(filePath);
        await using var parquetWriter = await ParquetWriter.CreateAsync(schema, fileStream, cancellationToken: cancellationToken);
        var batch = new List<object?[]>(_batchSize);

        // One row group per batch, so memory stays bounded.
        while (true)
        {
            batch.Clear();
            while (batch.Count < _batchSize && await reader.ReadAsync(cancellationToken))
                batch.Add(RowValues.Read(reader));
            if (batch.Count == 0) break;

            await ParquetTable.WriteRowGroupAsync(parquetWriter, schema, batch, cancellationToken);
            totalRows += batch.Count;
            progress?.Report(new ExportProgress { Stage = $"Processed {totalRows:N0} rows", Percentage = 40 });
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
                row[columnName] = RowValues.ForYaml(value);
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
}
