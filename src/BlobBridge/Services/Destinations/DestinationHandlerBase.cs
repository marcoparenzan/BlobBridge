using BlobBridge.Models;
using BlobBridge.Services.Utilities;
using System.Data.Common;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Base class for destination handlers with common functionality
/// </summary>
public abstract class DestinationHandlerBase : IDestinationHandler
{
    public abstract string[] SupportedTypes { get; }

    public virtual bool SupportsDestination(string destinationType)
    {
        return SupportedTypes.Any(t => t.Equals(destinationType, StringComparison.OrdinalIgnoreCase));
    }

    public abstract Task<int> ExportAsync(
        DbDataReader reader,
        string outputName,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[] identities,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Helper method to render templates (common across all handlers)
    /// </summary>
    protected string RenderTemplate(string template, QueryExport export, Source source, Destination destination)
    {
        return TemplateRenderer.Render(template, export, source, destination);
    }
}
