namespace ColdArchiver.Models;

public class PreviousBackupManifest
{
    public long BackupNumber { get; init; }
    
    public DirectoryManifest DirectoryManifest { get; init; }
}