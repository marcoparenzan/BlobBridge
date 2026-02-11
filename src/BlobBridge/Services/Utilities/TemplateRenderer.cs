using NodaTime;
using Scriban;
using BlobBridge.Models;
using ScribanTemplateContext = Scriban.TemplateContext;

namespace BlobBridge.Services.Utilities;

/// <summary>
/// Utility class for rendering Scriban templates with export context
/// </summary>
public static class TemplateRenderer
{
    /// <summary>
    /// Renders a Scriban template with export, source, and destination context
    /// </summary>
    public static string Render(string template, QueryExport export, Source source, Destination destination, Dictionary<string, string>? customParameters = null)
    {
        try
        {
            // Create template context
            var instant = SystemClock.Instance.GetCurrentInstant();
            var localZone = DateTimeZoneProviders.Tzdb.GetSystemDefault();

            var context = new Models.TemplateContext
            {
                Export = new ExportInfo
                {
                    Query = export.Query,
                    TableName = export.TableName,
                    Format = export.Format,
                    Description = export.Description
                },
                Source = new SourceInfo
                {
                    Name = source.Name,
                    Type = source.Type
                },
                Destination = new DestinationInfo
                {
                    Name = destination.Name,
                    Type = destination.Type,
                    ContainerName = destination.ContainerName
                },
                Now = new DateTimeInfo(instant, localZone),
                UtcNow = new DateTimeInfo(instant, DateTimeZone.Utc),
                Parameters = customParameters ?? new Dictionary<string, string>()
            };

            // Parse and render template
            var scribanTemplate = Template.Parse(template);
            if (scribanTemplate.HasErrors)
            {
                var errors = string.Join(", ", scribanTemplate.Messages);
                throw new InvalidOperationException($"Template parsing errors: {errors}");
            }

            var result = scribanTemplate.Render(context, member => member.Name);
            return result;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to render template '{template}': {ex.Message}", ex);
        }
    }
}
