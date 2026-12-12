using System.Reflection;
using Spectre.Console.Cli;
using BlobBridge.Commands;

var app = new CommandApp<SqlCommand>();

app.Configure(config =>
{
    config.SetApplicationName("blobbridge");
    config.SetApplicationVersion(Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown");

    config.AddExample("config.yaml");
    config.AddExample("config.yaml", "--param", "region=eu");
});

return await app.RunAsync(args);
