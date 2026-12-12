using NodaTime;
using Scriban;
using Scriban.Runtime;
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
                    ContainerName = destination.ContainerName ?? ""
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

            var scriptContext = new ScribanTemplateContext();
            scriptContext.PushGlobal(Expose(context));
            return scribanTemplate.Render(scriptContext);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to render template '{template}': {ex.Message}", ex);
        }
    }

    /// <summary>
    /// The members of a model, each under its own name and in camelCase: <c>Now.DatePath</c> and <c>now.datePath</c>.
    /// </summary>
    private static ScriptObject Expose(object model)
    {
        var script = new ScriptObject();
        var members = model.GetType().GetProperties()
            .Select(property => (property.Name, Value: property.GetValue(model) switch
            {
                Dictionary<string, string> dictionary => FromDictionary(dictionary),
                { } nested when nested.GetType().Namespace == typeof(DateTimeInfo).Namespace => Expose(nested),
                var value => value,
            }))
            .ToList();
        foreach (var (name, value) in members) script[name] = value;
        // A member that already has the camelCase name wins: "M" (month) does not hide "m" (minute).
        foreach (var (name, value) in members)
        {
            var camel = char.ToLowerInvariant(name[0]) + name[1..];
            if (!script.ContainsKey(camel)) script[camel] = value;
        }
        return script;
    }

    private static ScriptObject FromDictionary(Dictionary<string, string> dictionary)
    {
        var script = new ScriptObject();
        foreach (var (key, value) in dictionary) script[key] = value;
        return script;
    }
}
