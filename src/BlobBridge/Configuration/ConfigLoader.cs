using BlobBridge.Models;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace BlobBridge.Configuration;

/// <summary>Reads a configuration file. A key that does not exist is an error.</summary>
public static class ConfigLoader
{
    public static ExportConfiguration Parse(string yaml) => new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build()
        .Deserialize<ExportConfiguration>(yaml) ?? new ExportConfiguration();
}
