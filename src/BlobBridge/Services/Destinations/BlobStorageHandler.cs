using Azure.Storage.Blobs;
using BlobBridge.Models;
using BlobBridge.Services.Exports;
using BlobBridge.Services.Utilities;
using System.Data.Common;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Handles exports to Azure Blob Storage
/// </summary>
public class BlobStorageHandler : DestinationHandlerBase
{
    private readonly SqlExportService _exporter;

    public override string[] SupportedTypes => new[] { "azureblobstorage", "blobstorage", "blob" };

    public BlobStorageHandler(SqlExportService exporter)
    {
        _exporter = exporter;
    }

    public override async Task<int> ExportAsync(
        DbDataReader reader,
        string outputName,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[] identities,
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

            progress?.Report(new ExportProgress { Stage = "Uploading to Azure Blob Storage", Percentage = 70 });

            // Upload to blob storage
            await UploadToBlobStorageAsync(tempFile, outputName, destination, identities, cancellationToken);

            return rowCount;
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    private async Task UploadToBlobStorageAsync(
        string filePath,
        string blobName,
        Destination destination,
        Identity[] identities,
        CancellationToken cancellationToken)
    {
        BlobServiceClient blobServiceClient;
        var authMethod = destination.AuthMethod.ToLowerInvariant();

        switch (authMethod)
        {
            case "connectionstring":
                if (string.IsNullOrEmpty(destination.ConnectionString))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': ConnectionString is required for ConnectionString auth method");

                blobServiceClient = new BlobServiceClient(destination.ConnectionString);
                break;

            case "identity":
                if (string.IsNullOrEmpty(destination.StorageAccountUrl))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': StorageAccountUrl is required for Identity auth method");
                if (string.IsNullOrEmpty(destination.IdentityName))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': IdentityName is required for Identity auth method");

                var identity = AuthenticationHelper.ResolveIdentity(
                    destination.IdentityName, identities, destination.Name);
                var credential = AuthenticationHelper.CreateCredential(identity);

                blobServiceClient = new BlobServiceClient(new Uri(destination.StorageAccountUrl), credential);
                break;

            case "sastoken":
                if (string.IsNullOrEmpty(destination.StorageAccountUrl))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': StorageAccountUrl is required for SasToken auth method");
                if (string.IsNullOrEmpty(destination.SasToken))
                    throw new InvalidOperationException(
                        $"Destination '{destination.Name}': SasToken is required for SasToken auth method");

                var sasUri = new Uri($"{destination.StorageAccountUrl.TrimEnd('/')}?{destination.SasToken.TrimStart('?')}");
                blobServiceClient = new BlobServiceClient(sasUri);
                break;

            default:
                throw new NotSupportedException(
                    $"Authentication method '{destination.AuthMethod}' is not supported");
        }

        var containerClient = blobServiceClient.GetBlobContainerClient(destination.ContainerName!);
        await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var blobClient = containerClient.GetBlobClient(blobName);
        await using var fileStream = File.OpenRead(filePath);
        await blobClient.UploadAsync(fileStream, overwrite: true, cancellationToken);
    }
}
