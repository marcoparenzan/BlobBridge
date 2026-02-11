using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel;
using BlobBridge.Models;
using BlobBridge.Services;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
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
        AnsiConsole.MarkupLine("[bold blue]BlobBridge[/] - Export SQL data to Blob destinations (Parquet/JSON/YAML)");
        AnsiConsole.WriteLine();

        // Validate configuration file exists
        if (!File.Exists(settings.ConfigFile))
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Configuration file '{settings.ConfigFile}' not found");
            return 1;
        }

        // Load and deserialize YAML configuration
        ExportConfiguration config;
        try
        {
            AnsiConsole.MarkupLine($"[dim]Loading configuration from:[/] {settings.ConfigFile}");
            var yamlContent = await File.ReadAllTextAsync(settings.ConfigFile, cancellationToken);

            var deserializer = new DeserializerBuilder()
                .WithNamingConvention(CamelCaseNamingConvention.Instance)
                .Build();

            // Ora usa ExportConfiguration
            config = deserializer.Deserialize<ExportConfiguration>(yamlContent);
            AnsiConsole.MarkupLine("[green]✓[/] Configuration loaded successfully");
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]Error:[/] Failed to load configuration: {ex.Message}");
            return 1;
        }

        AnsiConsole.WriteLine();

        // Validate identities first
        var identityNames = new HashSet<string>();
        if (config.Identities != null)
        {
            foreach (var identity in config.Identities)
            {
                if (string.IsNullOrEmpty(identity.Name))
                {
                    AnsiConsole.MarkupLine("[red]Error:[/] Identity name is required");
                    return 1;
                }

                if (!identityNames.Add(identity.Name))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Duplicate identity name: '{identity.Name.EscapeMarkup()}'");
                    return 1;
                }

                var identityType = identity.Type.ToLowerInvariant();
                var validIdentityTypes = new[] { "serviceprincipal", "managedidentity" };

                if (!validIdentityTypes.Contains(identityType))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Identity '{identity.Name.EscapeMarkup()}': Invalid type '{identity.Type.EscapeMarkup()}'. Valid types: ServicePrincipal, ManagedIdentity");
                    return 1;
                }

                // Validate based on identity type
                if (identityType == "serviceprincipal")
                {
                    if (string.IsNullOrEmpty(identity.TenantId))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Identity '{identity.Name.EscapeMarkup()}': tenantId is required for ServicePrincipal");
                        return 1;
                    }
                    if (string.IsNullOrEmpty(identity.ClientId))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Identity '{identity.Name.EscapeMarkup()}': clientId is required for ServicePrincipal");
                        return 1;
                    }
                    if (string.IsNullOrEmpty(identity.ClientSecret))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Identity '{identity.Name.EscapeMarkup()}': clientSecret is required for ServicePrincipal");
                        return 1;
                    }
                }
                else if (identityType == "managedidentity")
                {
                    // managedIdentityClientId is optional (for user-assigned, empty for system-assigned)
                }
            }
        }

        // Validate configuration
        if (config.Sources == null || config.Sources.Length == 0)
        {
            AnsiConsole.MarkupLine("[red]Error:[/] At least one source must be configured");
            return 1;
        }

        // Validate sources
        var sourceNames = new HashSet<string>();
        foreach (var src in config.Sources)
        {
            if (string.IsNullOrEmpty(src.Name))
            {
                AnsiConsole.MarkupLine("[red]Error:[/] Source name is required");
                return 1;
            }

            if (!sourceNames.Add(src.Name))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Duplicate source name: '{src.Name.EscapeMarkup()}'");
                return 1;
            }

            // Validate identity reference if specified
            if (!string.IsNullOrEmpty(src.IdentityName))
            {
                if (!identityNames.Contains(src.IdentityName))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Source '{src.Name.EscapeMarkup()}': Identity '{src.IdentityName.EscapeMarkup()}' not found");
                    return 1;
                }
                // If identity is specified, connection string is optional (for Azure SQL with Managed Identity)
            }
            else if (string.IsNullOrEmpty(src.ConnectionString))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Source '{src.Name.EscapeMarkup()}': Either connectionString or identityName is required");
                return 1;
            }

            var validTypes = new[] { "sqlserver", "postgresql" };
            if (!validTypes.Contains(src.Type.ToLowerInvariant()))
            {
                AnsiConsole.MarkupLine($"[yellow]Warning:[/] Source '{src.Name.EscapeMarkup()}': Type '{src.Type.EscapeMarkup()}' may not be supported. Supported types: SqlServer, PostgreSql");
            }
        }

        if (config.Destinations == null || config.Destinations.Length == 0)
        {
            AnsiConsole.MarkupLine("[red]Error:[/] At least one destination must be configured");
            return 1;
        }

        // Validate destinations
        var destinationNames = new HashSet<string>();
        foreach (var dest in config.Destinations)
        {
            if (string.IsNullOrEmpty(dest.Name))
            {
                AnsiConsole.MarkupLine("[red]Error:[/] Destination name is required");
                return 1;
            }

            if (!destinationNames.Add(dest.Name))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Duplicate destination name: '{dest.Name.EscapeMarkup()}'");
                return 1;
            }

            // Validate destination type
            var destType = dest.Type.ToLowerInvariant();
            var validDestTypes = new[] { "azureblobstorage", "azuredatalake", "azuredatalakestorage", "eventhub", "azureeventhub", "servicebus", "azureservicebus", "rabbitmq", "amqp" };

            if (!validDestTypes.Contains(destType))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': Invalid type '{dest.Type.EscapeMarkup()}'. Valid options: AzureBlobStorage, AzureDataLake, EventHub, ServiceBus, RabbitMQ");
                return 1;
            }

            // Validate authentication method
            var authMethod = dest.AuthMethod.ToLowerInvariant();
            var validAuthMethods = new[] { "connectionstring", "identity", "sastoken" };

            if (!validAuthMethods.Contains(authMethod))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': Invalid authMethod '{dest.AuthMethod.EscapeMarkup()}'. Valid options: ConnectionString, Identity, SasToken");
                return 1;
            }

            // Validate required fields based on auth method and destination type
            var isEventHub = destType == "eventhub" || destType == "azureeventhub";
            var isServiceBus = destType == "servicebus" || destType == "azureservicebus";
            var isRabbitMQ = destType == "rabbitmq" || destType == "amqp";

            // RabbitMQ doesn't use standard authMethod, skip validation for it
            if (!isRabbitMQ)
            {
                switch (authMethod)
            {
                case "connectionstring":
                    if (string.IsNullOrEmpty(dest.ConnectionString))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': connectionString is required for ConnectionString auth method");
                        return 1;
                    }
                    break;

                case "identity":
                    // For Event Hub or Service Bus, we need namespace instead of storageAccountUrl
                    if (isEventHub)
                    {
                        if (string.IsNullOrEmpty(dest.EventHubNamespace))
                        {
                            AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': eventHubNamespace is required for EventHub with Identity auth method");
                            return 1;
                        }
                    }
                    else if (isServiceBus)
                    {
                        if (string.IsNullOrEmpty(dest.ServiceBusNamespace))
                        {
                            AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': serviceBusNamespace is required for ServiceBus with Identity auth method");
                            return 1;
                        }
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(dest.StorageAccountUrl))
                        {
                            AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': storageAccountUrl is required for Identity auth method");
                            return 1;
                        }
                    }

                    if (string.IsNullOrEmpty(dest.IdentityName))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': identityName is required for Identity auth method");
                        return 1;
                    }
                    if (!identityNames.Contains(dest.IdentityName))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': Identity '{dest.IdentityName.EscapeMarkup()}' not found");
                        return 1;
                    }
                    break;

                case "sastoken":
                    if (isEventHub || isServiceBus)
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': SasToken auth method is not supported for EventHub or ServiceBus destinations");
                        return 1;
                    }

                    if (string.IsNullOrEmpty(dest.StorageAccountUrl))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': storageAccountUrl is required for SasToken auth method");
                        return 1;
                    }
                    if (string.IsNullOrEmpty(dest.SasToken))
                    {
                        AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': sasToken is required for SasToken auth method");
                        return 1;
                    }
                    break;
            }
            }

            // Validate RabbitMQ specific fields
            if (isRabbitMQ)
            {
                if (string.IsNullOrEmpty(dest.RabbitMQHost))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': rabbitMQHost is required for RabbitMQ type");
                    return 1;
                }

                // Either queueName or exchange should be specified
                if (string.IsNullOrEmpty(dest.RabbitMQQueueName) && string.IsNullOrEmpty(dest.RabbitMQExchange))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': either rabbitMQQueueName or rabbitMQExchange is required for RabbitMQ type");
                    return 1;
                }
            }

            // Validate container/filesystem/eventhub/servicebus name based on destination type
            if (!isRabbitMQ)
            {
                if (destType == "azuredatalake" || destType == "azuredatalakestorage")
            {
                if (string.IsNullOrEmpty(dest.FileSystemName))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': fileSystemName is required for AzureDataLake type");
                    return 1;
                }
            }
            else if (isEventHub)
            {
                if (string.IsNullOrEmpty(dest.EventHubName))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': eventHubName is required for EventHub type");
                    return 1;
                }
            }
            else if (isServiceBus)
            {
                // Service Bus requires either queueName or topicName (but not both)
                var hasQueue = !string.IsNullOrEmpty(dest.QueueName);
                var hasTopic = !string.IsNullOrEmpty(dest.TopicName);

                if (!hasQueue && !hasTopic)
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': either queueName or topicName is required for ServiceBus type");
                    return 1;
                }

                if (hasQueue && hasTopic)
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': specify either queueName or topicName, not both");
                    return 1;
                }
            }
            else // AzureBlobStorage
            {
                if (string.IsNullOrEmpty(dest.ContainerName))
                {
                    AnsiConsole.MarkupLine($"[red]Error:[/] Destination '{dest.Name.EscapeMarkup()}': containerName is required for AzureBlobStorage type");
                    return 1;
                }
            }
            }
        }

        if (config.Exports == null || config.Exports.Length == 0)
        {
            AnsiConsole.MarkupLine("[red]Error:[/] At least one export configuration is required");
            return 1;
        }

        // Validate each export
        for (int i = 0; i < config.Exports.Length; i++)
        {
            var export = config.Exports[i];

            if (string.IsNullOrEmpty(export.SourceName))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Export #{i + 1}: 'sourceName' is required");
                return 1;
            }

            // Check if source exists
            if (!sourceNames.Contains(export.SourceName))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Export #{i + 1}: Source '{export.SourceName.EscapeMarkup()}' not found");
                return 1;
            }

            if (string.IsNullOrEmpty(export.Query) && string.IsNullOrEmpty(export.TableName))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Export #{i + 1}: Either 'query' or 'tableName' must be specified");
                return 1;
            }

            if (string.IsNullOrEmpty(export.DestinationName))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Export #{i + 1}: 'destinationName' is required");
                return 1;
            }

            // Check if destination exists
            if (!destinationNames.Contains(export.DestinationName))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Export #{i + 1}: Destination '{export.DestinationName.EscapeMarkup()}' not found");
                return 1;
            }

            if (string.IsNullOrEmpty(export.OutputName))
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Export #{i + 1}: 'outputName' is required");
                return 1;
            }

            // Validate format
            var format = export.Format.ToLowerInvariant();
            if (format != "parquet" && format != "json" && format != "yaml" && format != "yml")
            {
                AnsiConsole.MarkupLine($"[red]Error:[/] Export #{i + 1}: Invalid format '{export.Format.EscapeMarkup()}'. Supported formats: parquet, json, yaml");
                return 1;
            }

            // Validate file extension matches format
            var expectedExtension = format switch
            {
                "parquet" => ".parquet",
                "json" => ".json",
                "yaml" or "yml" => ".yaml",
                _ => ""
            };

            if (!string.IsNullOrEmpty(expectedExtension) &&
                !export.OutputName.EndsWith(expectedExtension, StringComparison.OrdinalIgnoreCase) &&
                !(format == "yaml" && export.OutputName.EndsWith(".yml", StringComparison.OrdinalIgnoreCase)))
            {
                AnsiConsole.MarkupLine($"[yellow]Warning:[/] Export #{i + 1}: Output name should end with '{expectedExtension}' for format '{format}'");
            }
        }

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
                    $"[cyan]{identity.Name}[/]",
                    $"[{typeColor}]{identity.Type}[/]",
                    $"[dim]{details}[/]"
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
                $"[cyan]{src.Name}[/]",
                $"[{typeColor}]{src.Type}[/]",
                string.IsNullOrEmpty(src.IdentityName)
                    ? MaskConnectionString(src.ConnectionString ?? "")
                    : $"[green]Identity:[/] {src.IdentityName}"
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
                "connectionstring" => MaskConnectionString(dest.ConnectionString ?? ""),
                "identity" => $"[green]Identity:[/] {dest.IdentityName}",
                "sastoken" => MaskConnectionString(dest.SasToken ?? ""),
                _ => "N/A"
            };

            // Override details for RabbitMQ
            var destTypeLower = dest.Type.ToLowerInvariant();
            if (destTypeLower == "rabbitmq" || destTypeLower == "amqp")
            {
                details = $"[dim]Host:[/] {dest.RabbitMQHost}:{dest.RabbitMQPort ?? 5672}, [dim]User:[/] {dest.RabbitMQUsername ?? "guest"}";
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
                $"[cyan]{dest.Name}[/]",
                $"[{typeColor}]{dest.Type}[/]",
                $"[{authColor}]{dest.AuthMethod}[/]",
                dest.GetContainerOrFileSystemName(),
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
                ? $"[dim]Query:[/] {TruncateString(export.Query, 30)}" 
                : $"[dim]Table:[/] {export.TableName}";

            var formatColor = export.Format.ToLowerInvariant() switch
            {
                "parquet" => "blue",
                "json" => "yellow",
                "yaml" or "yml" => "green",
                _ => "dim"
            };

            exportsTable.AddRow(
                (i + 1).ToString(),
                $"[blue]{export.SourceName}[/]",
                queryInfo,
                $"[yellow]{export.DestinationName}[/]",
                $"[cyan]{export.OutputName}[/]",
                $"[{formatColor}]{export.Format.ToUpperInvariant()}[/]",
                export.Description ?? "[dim]N/A[/]"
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
                    AnsiConsole.MarkupLine($"[yellow]Warning:[/] Invalid parameter format '{param}'. Expected 'key=value'");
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
                             (settings.Parameters == null || !settings.Parameters.Any(p => p.StartsWith($"{param.Key.EscapeMarkup()}="))))
                    ? "[dim](from YAML)[/]"
                    : (settings.Parameters != null && settings.Parameters.Any(p => p.StartsWith($"{param.Key.EscapeMarkup()}=")))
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

                        var exportTask = ctx.AddTask($"[cyan]{exportName}[/]");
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
                    result.BlobName,
                    $"[blue]{result.SourceName}[/]",
                    $"[yellow]{result.DestinationName}[/]",
                    status,
                    rows,
                    size,
                    duration
                );
            }

            AnsiConsole.Write(resultsTable);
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

        AnsiConsole.MarkupLine("\n[bold green]Success![/] All data exported to Azure Storage");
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



