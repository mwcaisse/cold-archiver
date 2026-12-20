namespace ColdArchiver.Models;

public class BackupCatalogFile
{
    /// <summary>
    /// Path of this entry locally on disc
    /// </summary>
    public required string LocalPath { get; set; }
    
    /// <summary>
    /// The path of this object in S3
    /// </summary>
    public required string S3Path { get; set; }
    
    public long? SizeBytes { get; set; }
    
    public string? Sha256Hash { get; set; }

    public void UpdateSizeAndHash(FileMetadata metadata)
    {
        this.SizeBytes = metadata.SizeBytes;
        this.Sha256Hash = metadata.Sha256Hash;
    }
}

public class BackupCatalog
{
    public long BackupNumber { get; set; }
    
    public BackupCatalogFile BackupCatalogDb { get; set; }
    
    public BackupCatalogFile BackupManifestDb { get; set; }
    
    public BackupCatalogFile BackupArchive { get; set; }
    
}

