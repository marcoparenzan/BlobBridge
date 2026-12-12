using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel;
using BlobBridge.Configuration;
using BlobBridge.Models;
using BlobBridge.Services;
using BlobBridge.Services.Exports;

namespace BlobBridge.Commands;

public class SqlCommand : AsyncCommand<SqlCommand.Settings>
{
    public class Settings : CommandSettings
    {
        [CommandArgument(0, "<CONFIG_FILE>")]
        [Description("Path to YAML configuration file")]
        public string ConfigFile { get; set; } = string.Empty;

        [CommandOption("--param|-p")]
        [Description("Custom parameters in key=value format (can be specified multiple times)")]
        public string[] Parameters { get; set; } = Array.Empty<string>();
    }

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        AnsiConsole.MarkupLine("[bold blue]BlobBridge[/] - Export SQL data (Parquet/JSON/YAML)");
        AnsiConsole.WriteLine();

        // Validate configuration file exists
        if (!File.Exists(settings.ConfigFile))
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Configuration file '{settings.ConfigFile.EscapeMarkup()}' not found");
            return 1;
        }

        // Load and deserialize YAML configuration
        ExportConfiguration config;
        try
        {
            AnsiConsole.MarkupLine($"[dim]Loading configuration from:[/] {settings.ConfigFile.EscapeMarkup()}");
            var yamlContent = await File.ReadAllTextAsync(settings.ConfigFile, cancellationToken);

            config = ConfigLoader.Parse(yamlContent);
            AnsiConsole.MarkupLine("[green]✓[/] Configuration loaded successfully");
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Failed to load configuration: {ex.Message.EscapeMarkup()}");
            return 1;
        }

        AnsiConsole.WriteLine();

        var issues = ConfigValidator.Validate(config);
        foreach (var issue in issues)
            AnsiConsole.MarkupLine($"[{(issue.IsError ? "red" : "yellow")}]{(issue.IsError ? "Error" : "Warning")}:[/] {issue.Message.EscapeMarkup()}");
        if (issues.Any(issue => issue.IsError))
            return 1;

        // Display identities summary (if any)
        if (config.Identities != null && config.Identities.Length > 0)
        {
            AnsiConsole.MarkupLine("[bold]Configured identities:[/]");
            var identityTable = new Table();
            identityTable.Border(TableBorder.Rounded);
            identityTable.AddColumn("Name");
            identityTable.AddColumn("Type");
            identityTable.AddColumn("Details");

            foreach (var identity in config.Identities)
            {
                var typeColor = identity.Type.ToLowerInvariant() switch
                {
                    "serviceprincipal" => "blue",
                    "managedidentity" => "green",
                    _ => "dim"
                };

                var details = identity.Type.ToLowerInvariant() switch
                {
                    "serviceprincipal" => $"Tenant: {MaskValue(identity.TenantId ?? "")}, Client: {MaskValue(identity.ClientId ?? "")}",
                    "managedidentity" => string.IsNullOrEmpty(identity.ManagedIdentityClientId)
                        ? "System-assigned"
                        : $"User-assigned: {MaskValue(identity.ManagedIdentityClientId)}",
                    _ => "N/A"
                };

                identityTable.AddRow(
                    $"[cyan]{identity.Name.EscapeMarkup()}[/]",
                    $"[{typeColor}]{identity.Type.EscapeMarkup()}[/]",
                    $"[dim]{details.EscapeMarkup()}[/]"
                );
            }

            AnsiConsole.Write(identityTable);
            AnsiConsole.WriteLine();
        }

        // Display sources summary
        AnsiConsole.MarkupLine("[bold]Configured sources:[/]");
        var srcTable = new Table();
        srcTable.Border(TableBorder.Rounded);
        srcTable.AddColumn("Name");
        srcTable.AddColumn("Type");
        srcTable.AddColumn("Connection");

        foreach (var src in config.Sources)
        {
            var typeColor = src.Type.ToLowerInvariant() switch
            {
                "sqlserver" => "blue",
                "postgresql" => "green",
                _ => "dim"
            };

            srcTable.AddRow(
                $"[cyan]{src.Name.EscapeMarkup()}[/]",
                $"[{typeColor}]{src.Type.EscapeMarkup()}[/]",
                string.IsNullOrEmpty(src.IdentityName)
                    ? MaskConnectionString(src.ConnectionString ?? "").EscapeMarkup()
                    : $"[green]Identity:[/] {src.IdentityName.EscapeMarkup()}"
            );
        }

        AnsiConsole.Write(srcTable);
        AnsiConsole.WriteLine();

        // Display destinations summary
        AnsiConsole.MarkupLine("[bold]Configured destinations:[/]");
        var destTable = new Table();
        destTable.Border(TableBorder.Rounded);
        destTable.AddColumn("Name");
        destTable.AddColumn("Type");
        destTable.AddColumn("Auth Method");
        destTable.AddColumn("Target");
        destTable.AddColumn("Details");

        foreach (var dest in config.Destinations)
        {
            var authColor = dest.AuthMethod.ToLowerInvariant() switch
            {
                "connectionstring" => "yellow",
                "identity" => "blue",
                "sastoken" => "cyan",
                _ => "dim"
            };

            var details = dest.AuthMethod.ToLowerInvariant() switch
            {
                "connectionstring" => MaskConnectionString(dest.ConnectionString ?? "").EscapeMarkup(),
                "identity" => $"[green]Identity:[/] {dest.IdentityName.EscapeMarkup()}",
                "serviceprincipal" => "Service principal",
                "managedidentity" => "Managed identity",
                "sastoken" => MaskConnectionString(dest.SasToken ?? "").EscapeMarkup(),
                _ => "N/A"
            };

            // Override details for RabbitMQ
            var destTypeLower = dest.Type.ToLowerInvariant();
            if (destTypeLower == "rabbitmq" || destTypeLower == "amqp")
            {
                details = $"[dim]Host:[/] {dest.RabbitMQHost.EscapeMarkup()}:{dest.RabbitMQPort ?? 5672}, [dim]User:[/] {(dest.RabbitMQUsername ?? "guest").EscapeMarkup()}";
            }

            var typeColor = dest.Type.ToLowerInvariant() switch
            {
                "azureblobstorage" => "blue",
                "azuredatalake" => "green",
                "azuredatalakestorage" => "green",
                "eventhub" => "magenta",
                "azureeventhub" => "magenta",
                "servicebus" => "yellow",
                "azureservicebus" => "yellow",
                "rabbitmq" => "orange1",
                "amqp" => "orange1",
                _ => "dim"
            };

            destTable.AddRow(
                $"[cyan]{dest.Name.EscapeMarkup()}[/]",
                $"[{typeColor}]{dest.Type.EscapeMarkup()}[/]",
                $"[{authColor}]{dest.AuthMethod.EscapeMarkup()}[/]",
                dest.GetContainerOrFileSystemName().EscapeMarkup(),
                $"[dim]{details}[/]"
            );
        }

        AnsiConsole.Write(destTable);
        AnsiConsole.WriteLine();

        // Display configuration summary
        var table = new Table();
        table.Border(TableBorder.Rounded);
        table.AddColumn("[bold]Setting[/]");
        table.AddColumn("[bold]Value[/]");

        table.AddRow("Sources", $"[cyan]{config.Sources.Length}[/]");
        table.AddRow("Destinations", $"[cyan]{config.Destinations.Length}[/]");
        table.AddRow("Exports Count", $"[cyan]{config.Exports.Length}[/]");
        table.AddRow("Batch Size", config.BatchSize.ToString());

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();

        // Display exports summary
        AnsiConsole.MarkupLine("[bold]Exports to process:[/]");
        var exportsTable = new Table();
        exportsTable.Border(TableBorder.Rounded);
        exportsTable.AddColumn("#");
        exportsTable.AddColumn("Source");
        exportsTable.AddColumn("Query/Table");
        exportsTable.AddColumn("Destination");
        exportsTable.AddColumn("Output Name");
        exportsTable.AddColumn("Format");
        exportsTable.AddColumn("Description");

        for (int i = 0; i < config.Exports.Length; i++)
        {
            var export = config.Exports[i];
            var queryInfo = export.Query != null 
                ? $"[dim]Query:[/] {TruncateString(export.Query, 30).EscapeMarkup()}" 
                : $"[dim]Table:[/] {export.TableName.EscapeMarkup()}";

            var formatColor = export.Format.ToLowerInvariant() switch
            {
                "parquet" => "blue",
                "json" => "yellow",
                "yaml" or "yml" => "green",
                _ => "dim"
            };

            exportsTable.AddRow(
                (i + 1).ToString(),
                $"[blue]{export.SourceName.EscapeMarkup()}[/]",
                queryInfo,
                $"[yellow]{export.DestinationName.EscapeMarkup()}[/]",
                $"[cyan]{export.OutputName.EscapeMarkup()}[/]",
                $"[{formatColor}]{export.Format.ToUpperInvariant()}[/]",
                export.Description?.EscapeMarkup() ?? "[dim]N/A[/]"
            );
        }

        AnsiConsole.Write(exportsTable);
        AnsiConsole.WriteLine();

        // Merge custom parameters from YAML and command line
        // Command line parameters override YAML parameters
        var customParameters = new Dictionary<string, string>();

        // First, load parameters from YAML configuration
        if (config.Parameters != null && config.Parameters.Count > 0)
        {
            foreach (var param in config.Parameters)
            {
                customParameters[param.Key] = param.Value;
            }
        }

        // Then, override with command line parameters
        if (settings.Parameters != null && settings.Parameters.Length > 0)
        {
            foreach (var param in settings.Parameters)
            {
                var parts = param.Split('=', 2);
                if (parts.Length == 2)
                {
                    var key = parts[0].Trim();
                    var value = parts[1].Trim();
                    customParameters[key] = value;
                }
                else
                {
                    AnsiConsole.MarkupLine($"[yellow]Warning:[/] Invalid parameter format '{param.EscapeMarkup()}'. Expected 'key=value'");
                }
            }
        }

        // Display final parameters (if any)
        if (customParameters.Count > 0)
        {
            AnsiConsole.MarkupLine("[bold]Custom parameters:[/]");
            foreach (var param in customParameters.OrderBy(p => p.Key))
            {
                var source = (config.Parameters != null && config.Parameters.ContainsKey(param.Key) && 
                             (settings.Parameters == null || !settings.Parameters.Any(p => p.StartsWith($"{param.Key}="))))
                    ? "[dim](from YAML)[/]"
                    : (settings.Parameters != null && settings.Parameters.Any(p => p.StartsWith($"{param.Key}=")))
                        ? "[dim](from CLI)[/]"
                        : "";
                AnsiConsole.MarkupLine($"  [cyan]{param.Key.EscapeMarkup()}[/] = [yellow]{param.Value.EscapeMarkup()}[/] {source}");
            }
            AnsiConsole.WriteLine();
        }

        // Execute export process for each query
        int successCount = 0;
        int failureCount = 0;
        var exportResults = new List<SqlExportResult>();

        // Create exporter instance
        var exporter = new SqlExportService(config.BatchSize);

        await AnsiConsole.Progress()
            .Columns(
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new SpinnerColumn()
            )
            .StartAsync(async ctx =>
            {
                var overallTask = ctx.AddTask("[bold]Overall Progress[/]", maxValue: config.Exports.Length);

                for (int i = 0; i < config.Exports.Length; i++)
                {
                    var export = config.Exports[i];
                    var exportName = export.Description ?? $"Export #{i + 1}";

                    try
                    {
                        // Find the source
                        var source = config.Sources.FirstOrDefault(s => s.Name == export.SourceName);
                        if (source == null)
                        {
                            AnsiConsole.MarkupLine($"[red]✗[/] {exportName.EscapeMarkup()}: Source '{export.SourceName.EscapeMarkup()}' not found");
                            failureCount++;
                            overallTask.Increment(1);
                            continue;
                        }

                        // Find the destination
                        var destination = config.Destinations.FirstOrDefault(d => d.Name == export.DestinationName);
                        if (destination == null)
                        {
                            AnsiConsole.MarkupLine($"[red]✗[/] {exportName.EscapeMarkup()}: Destination '{export.DestinationName.EscapeMarkup()}' not found");
                            failureCount++;
                            overallTask.Increment(1);
                            continue;
                        }

                        var exportTask = ctx.AddTask($"[cyan]{exportName.EscapeMarkup()}[/]");
                        exportTask.MaxValue = 100;

                        AnsiConsole.MarkupLine($"\n[bold]Processing export {i + 1}/{config.Exports.Length}:[/] {exportName.EscapeMarkup()} → {source.Name.EscapeMarkup()} to {destination.Name.EscapeMarkup()}");

                        // Create progress reporter
                        var progress = new Progress<ExportProgress>(p =>
                        {
                            exportTask.Description = $"[cyan]{exportName.EscapeMarkup()}[/] - {p.Stage.EscapeMarkup()}";
                            exportTask.Value = p.Percentage;
                        });

                        // Execute the actual export
                        var result = await exporter.ExecuteAsync(export, source, destination, config.Identities, customParameters, progress, cancellationToken);
                        exportResults.Add(result);

                        exportTask.Value = 100;
                        exportTask.StopTask();

                        if (result.Success)
                        {
                            var fileSize = result.FileSize / 1024.0 / 1024.0; // Convert to MB
                            AnsiConsole.MarkupLine(
                                $"[green]✓[/] {exportName.EscapeMarkup()} → {source.Name.EscapeMarkup()} to {destination.Name.EscapeMarkup()} {export.OutputName.EscapeMarkup()} " +
                                $"[dim]({result.RowsProcessed:N0} rows, {fileSize:F2} MB, {result.Duration.TotalSeconds:F1}s)[/]"
                            );
                            successCount++;
                        }
                        else
                        {
                            AnsiConsole.MarkupLine($"[red]✗[/] {exportName.EscapeMarkup()}: {result.ErrorMessage.EscapeMarkup()}");
                            failureCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        AnsiConsole.MarkupLine($"[red]✗[/] {exportName.EscapeMarkup()}: {ex.Message.EscapeMarkup()}");
                        if (ex.InnerException != null)
                        {
                            AnsiConsole.MarkupLine($"[dim]   → {ex.InnerException.Message.EscapeMarkup()}[/]");
                        }
                        failureCount++;
                    }
                    finally
                    {
                        overallTask.Increment(1);
                    }
                }
            });

        AnsiConsole.WriteLine();

        // Display detailed results table
        if (exportResults.Count > 0)
        {
            var resultsTable = new Table();
            resultsTable.Border(TableBorder.Rounded);
            resultsTable.AddColumn("[bold]Export[/]");
            resultsTable.AddColumn("[bold]Source[/]");
            resultsTable.AddColumn("[bold]Destination[/]");
            resultsTable.AddColumn("[bold]Status[/]");
            resultsTable.AddColumn("[bold]Rows[/]", c => c.RightAligned());
            resultsTable.AddColumn("[bold]Size[/]", c => c.RightAligned());
            resultsTable.AddColumn("[bold]Duration[/]", c => c.RightAligned());

            foreach (var result in exportResults)
            {
                var status = result.Success 
                    ? "[green]Success[/]" 
                    : "[red]Failed[/]";

                var rows = result.Success ? $"{result.RowsProcessed:N0}" : "-";
                var size = result.Success ? $"{result.FileSize / 1024.0 / 1024.0:F2} MB" : "-";
                var duration = $"{result.Duration.TotalSeconds:F1}s";

                resultsTable.AddRow(
                    result.BlobName.EscapeMarkup(),
                    $"[blue]{result.SourceName.EscapeMarkup()}[/]",
                    $"[yellow]{result.DestinationName.EscapeMarkup()}[/]",
                    status,
                    rows,
                    size,
                    duration
                );
            }

            AnsiConsole.Write(resultsTable);
            AnsiConsole.WriteLine();
        }

        // Display final summary
        var summaryPanel = new Panel(
            new Markup($"[green]Successful:[/] {successCount}\n[red]Failed:[/] {failureCount}\n[cyan]Total:[/] {config.Exports.Length}")
        );
        summaryPanel.Header = new PanelHeader("[bold]Export Summary[/]");
        summaryPanel.Border = BoxBorder.Rounded;
        AnsiConsole.Write(summaryPanel);

        if (failureCount > 0)
        {
            AnsiConsole.MarkupLine("\n[yellow]Warning:[/] Some exports failed");
            return 1;
        }

        AnsiConsole.MarkupLine("\n[bold green]Success![/] All exports completed");
        return 0;
    }

    private static string MaskConnectionString(string connectionString)
    {
        if (string.IsNullOrEmpty(connectionString))
            return "N/A";

        if (connectionString.Length <= 20)
            return new string('*', connectionString.Length);

        return connectionString[..10] + "..." + new string('*', 10);
    }

    private static string MaskValue(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "N/A";

        if (value.Length <= 8)
            return new string('*', value.Length);

        return value[..4] + "..." + new string('*', 4);
    }

    private static string TruncateString(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            return value;

        return value[..(maxLength - 3)] + "...";
    }
}



