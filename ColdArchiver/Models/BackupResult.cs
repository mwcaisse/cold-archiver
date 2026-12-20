namespace ColdArchiver.Models;

public class BackupResult
{
    public required FileMetadata ArchiveMetadata { get; set; }
    
    public required FileMetadata ManifestMetadata { get; set; }
}