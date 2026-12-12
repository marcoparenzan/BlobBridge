using System.Text.RegularExpressions;
using BlobBridge.Configuration;
using BlobBridge.Models;
using BlobBridge.Services.Destinations;
using BlobBridge.Services.Utilities;

namespace BlobBridge.Tests;

public partial class ConfigurationTests
{
    private const string Header = """
        sources:
          - name: db
            type: SqlServer
            connectionString: "Server=.;Database=x"
        """;

    private static List<string> Errors(string yaml) =>
        ConfigValidator.Validate(ConfigLoader.Parse(yaml)).Where(i => i.IsError).Select(i => i.Message).ToList();

    private static string With(string destination, string export = "outputName: a.json") => $$"""
        {{Header}}
        destinations:
          - name: out
        {{destination}}
        exports:
          - sourceName: db
            tableName: dbo.T
            destinationName: out
            format: json
            {{export}}
        """;

    [Theory]
    [InlineData("ManagedIdentity", "")]
    [InlineData("ServicePrincipal", "\n    tenantId: t\n    clientId: c\n    clientSecret: s")]
    public void The_documented_token_methods_are_accepted(string method, string extra)
    {
        Assert.Empty(Errors(With($"    type: AzureBlobStorage\n    containerName: c\n    storageAccountUrl: https://x.blob.core.windows.net\n    authMethod: {method}{extra}")));
    }

    [Fact]
    public void A_message_destination_needs_no_output_name()
    {
        Assert.Empty(Errors(With("    type: EventHub\n    eventHubName: h\n    connectionString: x", "description: none")));
    }

    [Fact]
    public void RabbitMq_needs_no_authentication_method()
    {
        Assert.Empty(Errors(With("    type: RabbitMQ\n    rabbitMQHost: localhost\n    rabbitMQQueueName: q\n    authMethod: none")));
    }

    [Fact]
    public void Mistakes_are_all_reported()
    {
        var errors = Errors(With("    type: ServiceBus\n    authMethod: Nope\n    maxMessageBytes: 0", "description: none"));

        Assert.Contains(errors, e => e.Contains("queueName"));
        Assert.Contains(errors, e => e.Contains("Invalid authMethod"));
        Assert.Contains(errors, e => e.Contains("maxMessageBytes"));
    }

    [Fact]
    public void An_unknown_source_identity_is_reported()
    {
        var yaml = With("    type: AzureBlobStorage\n    containerName: c\n    connectionString: x")
            .Replace("type: SqlServer", "type: SqlServer\n    identityName: missing");

        Assert.Contains(Errors(yaml), e => e.Contains("'missing' not found"));
    }

    public static TheoryData<string> Examples()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "examples"), "*.yaml"))
            data.Add(Path.GetFileName(file));
        return data;
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public void Every_example_loads_validates_and_renders(string file)
    {
        var config = ConfigLoader.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "examples", file)));

        Assert.Empty(ConfigValidator.Validate(config).Where(i => i.IsError).Select(i => i.Message));

        var parameters = config.Exports!
            .SelectMany(e => Parameter().Matches($"{e.Query} {e.TableName} {e.OutputName}"))
            .Select(m => m.Groups[1].Value).Distinct().ToDictionary(name => name, name => "value");
        foreach (var export in config.Exports!)
        {
            var source = config.Sources!.First(s => s.Name == export.SourceName);
            var destination = config.Destinations!.First(d => d.Name == export.DestinationName);
            foreach (Match expression in Expression().Matches(export.OutputName ?? ""))
                Assert.True(TemplateRenderer.Render(expression.Value, export, source, destination, parameters) != "", $"{export.DestinationName}: {expression.Value} renders nothing");
        }
    }

    [Theory]
    [InlineData("{{ now.YYYY }}")]
    [InlineData("{{ Now.Year }}")]
    [InlineData("{{ now.datePath }}")]
    [InlineData("{{ now.MM }}{{ now.mm }}")]
    [InlineData("{{ utcNow.date }}")]
    [InlineData("{{ now.ISO8601Full }}")]
    [InlineData("{{ export.tableName }}")]
    [InlineData("{{ source.name }}")]
    [InlineData("{{ destination.containerName }}")]
    public void Templates_render_the_documented_names(string template)
    {
        var rendered = TemplateRenderer.Render(template,
            new QueryExport { TableName = "dbo.T", Format = "json" },
            new Source { Name = "db", Type = "SqlServer" },
            new Destination { Name = "out", Type = "blob", ContainerName = "c" });

        Assert.NotEqual("", rendered);
    }

    [Fact]
    public void Message_properties_become_service_bus_properties()
    {
        var properties = MessageDestinationHandler.ParseProperties("sessionId=s1, messageId=m,region=eu=west");
        var message = ServiceBusHandler.Message([1], "application/json", properties, 2);

        Assert.Equal("s1", message.SessionId);
        Assert.Equal("m-2", message.MessageId);
        Assert.Equal("eu=west", message.ApplicationProperties["region"]);
        Assert.Equal(2, message.ApplicationProperties["batchIndex"]);
    }

    [GeneratedRegex(@"\{\{[^}]*\}\}")]
    private static partial Regex Expression();

    [GeneratedRegex(@"parameters\.(\w+)")]
    private static partial Regex Parameter();
}
