namespace ColdArchiver.Models;

/// <summary>
/// Configuration for a specific backup target. Exists in the metadata folder (i.e. .coldarchiver/config.yaml)
/// </summary>
public class BackupConfiguration
{
    public string Name { get; set; }
}