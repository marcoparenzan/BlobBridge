using Azure.Storage.Files.DataLake;
using BlobBridge.Models;
using BlobBridge.Services.Exports;
using BlobBridge.Services.Utilities;
using System.Data.Common;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to Azure Data Lake Storage Gen2
/// </summary>
public class DataLakeHandler : DestinationHandlerBase
{
    private readonly SqlExportService _exporter;

    public override string[] SupportedTypes => new[] { "azuredatalake", "azuredatalakestorage", "datalake" };

    public DataLakeHandler(SqlExportService exporter)
    {
        _exporter = exporter;
    }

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
        SetCustomParameters(customParameters);
        var tempFile = Path.GetTempFileName();

        try
        {
            // Parse format
            var format = FormatParser.ParseFormat(export.Format, ExportFormat.Parquet);

            var formatName = format.ToString();
            progress?.Report(new ExportProgress { Stage = $"Converting to {formatName}", Percentage = 40 });

            // Write data to temporary file
            var rowCount = await _exporter.WriteBlobAsync(reader, tempFile, format, progress, cancellationToken);

            progress?.Report(new ExportProgress { Stage = "Uploading to Azure Data Lake Storage", Percentage = 70 });

            // Upload to data lake
            await UploadToDataLakeAsync(tempFile, outputName, destination, identities, cancellationToken);

            return new(rowCount, new FileInfo(tempFile).Length);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    private async Task UploadToDataLakeAsync(
        string filePath,
        string fileName,
        Destination destination,
        Identity[]? identities,
        CancellationToken cancellationToken)
    {
        DataLakeServiceClient dataLakeServiceClient;
        var authMethod = destination.AuthMethod.ToLowerInvariant();

        switch (authMethod)
        {
            case "connectionstring":
                if (string.IsNullOrEmpty(destination.ConnectionString))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': ConnectionString is required for ConnectionString auth method");

                dataLakeServiceClient = new DataLakeServiceClient(destination.ConnectionString);
                break;

            case "identity":
            case "serviceprincipal":
            case "managedidentity":
                if (string.IsNullOrEmpty(destination.StorageAccountUrl))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': StorageAccountUrl is required for {destination.AuthMethod} auth method");

                var credential = AuthenticationHelper.CredentialFor(destination, identities);
                dataLakeServiceClient = new DataLakeServiceClient(new Uri(ConvertBlobUrlToDfsUrl(destination.StorageAccountUrl)), credential);
                break;

            case "sastoken":
                if (string.IsNullOrEmpty(destination.StorageAccountUrl))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': StorageAccountUrl is required for SasToken auth method");
                if (string.IsNullOrEmpty(destination.SasToken))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': SasToken is required for SasToken auth method");

                var dfsUrlBase = ConvertBlobUrlToDfsUrl(destination.StorageAccountUrl);
                var sasUri = new Uri($"{dfsUrlBase.TrimEnd('/')}?{destination.SasToken.TrimStart('?')}");
                dataLakeServiceClient = new DataLakeServiceClient(sasUri);
                break;

            default:
                throw new NotSupportedException(
                    $"Authentication method '{destination.AuthMethod}' is not supported");
        }

        var fileSystemClient = dataLakeServiceClient.GetFileSystemClient(destination.FileSystemName!);
        await fileSystemClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var fileClient = fileSystemClient.GetFileClient(fileName);
        await using var fileStream = File.OpenRead(filePath);
        await fileClient.UploadAsync(fileStream, overwrite: true, cancellationToken);
    }

    private string ConvertBlobUrlToDfsUrl(string blobUrl)
    {
        return blobUrl.Replace(".blob.core.windows.net", ".dfs.core.windows.net");
    }
}
