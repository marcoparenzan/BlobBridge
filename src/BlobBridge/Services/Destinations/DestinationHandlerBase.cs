using BlobBridge.Models;
using BlobBridge.Services.Utilities;
using System.Data.Common;

namespace BlobBridge.Services.Destinations;

/// <summary>
/// Base class for destination handlers with common functionality
/// </summary>
public abstract class DestinationHandlerBase : IDestinationHandler
{
    protected Dictionary<string, string>? CustomParameters { get; private set; }

    public abstract string[] SupportedTypes { get; }

    public virtual bool SupportsDestination(string destinationType)
    {
        return SupportedTypes.Any(t => t.Equals(destinationType, StringComparison.OrdinalIgnoreCase));
    }

    public abstract Task<ExportOutcome> ExportAsync(
        DbDataReader reader,
        string outputName,
        Destination destination,
        QueryExport export,
        Source source,
        Identity[]? identities,
        Dictionary<string, string>? customParameters,
        IProgress<ExportProgress>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Helper method to render templates (common across all handlers)
    /// </summary>
    protected string RenderTemplate(string template, QueryExport export, Source source, Destination destination)
    {
        return TemplateRenderer.Render(template, export, source, destination, CustomParameters);
    }

    /// <summary>
    /// Sets the custom parameters for this handler instance
    /// </summary>
    protected void SetCustomParameters(Dictionary<string, string>? customParameters)
    {
        CustomParameters = customParameters;
    }
}
