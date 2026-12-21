using ColdArchiver.Models;
using ColdArchiver.Utils;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace ColdArchiver.Services;

public interface IBackupConfigurationService
{
    BackupConfiguration? Load(string backupDirectory);

    void Save(string backupDirectory, BackupConfiguration config);
}

public class BackupConfigurationService : IBackupConfigurationService
{

    private static string GetConfigurationFilePath(string backupDirectory)
    {
        return Path.Combine(backupDirectory, Constants.ColdArchiverMetadataDirectoryName, "config.yaml");
    }
    
    private static readonly IDeserializer Deserializer = new DeserializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();

    private static readonly ISerializer Serializer = new SerializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
    
    public BackupConfiguration? Load(string backupDirectory)
    {
        var configFile = GetConfigurationFilePath(backupDirectory);
        if (File.Exists(configFile))
        {
            var yaml = File.ReadAllText(configFile);
            return Deserializer.Deserialize<BackupConfiguration>(yaml);
        }

        return null;
    }

    public void Save(string backupDirectory, BackupConfiguration config)
    {
        var configFile = GetConfigurationFilePath(backupDirectory);
        Directory.CreateDirectory(Path.GetDirectoryName(configFile)!);
        
        var yaml = Serializer.Serialize(config);
        File.WriteAllText(configFile, yaml);
    }
}