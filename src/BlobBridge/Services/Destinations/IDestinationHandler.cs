using BlobBridge.Models;
using System.Data.Common;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Interface for destination handlers that process data export operations
/// </summary>
public interface IDestinationHandler
{
    /// <summary>
    /// Gets the destination types supported by this handler
    /// </summary>
    string[] SupportedTypes { get; }

    /// <summary>
    /// Determines if this handler supports the specified destination type
    /// </summary>
    bool SupportsDestination(string destinationType);

    /// <summary>
    /// Exports data from a database reader to the destination
    /// </summary>
    Task<ExportOutcome> ExportAsync(
        DbDataReader reader,
        string outputName,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[]? identities,
        Dictionary<string, string>? customParameters,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken);
}
