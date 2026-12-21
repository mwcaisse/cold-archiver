using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace ColdArchiver.Configuration;

public class ConfigurationLoader
{
    public const string DefaultConfigurationPath = "/etc/coldarchiver/config.yaml";
    public const string DefaultCredentialsPath = "/etc/coldarchiver/credentials.yaml";

    private static readonly IDeserializer _deserializer = new DeserializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
    
    public static Configuration LoadConfiguration(string? configurationPath = null)
    {
        var yaml = File.ReadAllText(configurationPath ?? DefaultConfigurationPath);
        return _deserializer.Deserialize<Configuration>(yaml);
    }

    public static Credentials LoadCredentials(string? credentialsPath = null)
    {
        var yaml = File.ReadAllText(credentialsPath ?? DefaultCredentialsPath);
        return _deserializer.Deserialize<Credentials>(yaml);
    }
}
