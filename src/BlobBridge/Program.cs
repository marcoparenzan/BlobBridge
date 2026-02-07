using Spectre.Console.Cli;
using BlobBridge.Commands;

var app = new CommandApp<SqlCommand>();

app.Configure(config =>
{
    config.SetApplicationName("blobbridge");
    config.SetApplicationVersion("1.0.0");

    config.AddExample("sql", "config.yaml");
    config.AddExample("sql", "path/to/export-config.yml");
});

return await app.RunAsync(args);
