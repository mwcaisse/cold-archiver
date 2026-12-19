using NodaTime;

namespace ColdArchiver.Models;

/// <summary>
/// This is the manifest
/// </summary>
public class DirectoryManifest : Dictionary<string, FileManifest>
{
    
}

public class FileManifest
{
    public string FileName { get; set; }
    
    /// <summary>
    /// Directory containing the file, relative to the backup root
    /// </summary>
    public string RelativeDirectory { get; set; }
    
    public long SizeBytes { get; set; }
    
    public string Sha256Hash { get; set; }
    
    public Instant LastModifiedAt { get; set; }

    public static FileManifest FromFileMetadata(FileMetadata metadata, string relativeDirectory)
    {
        return new FileManifest()
        {
            FileName = metadata.FileName,
            RelativeDirectory = relativeDirectory,
            SizeBytes = metadata.SizeBytes,
            Sha256Hash = metadata.Sha256Hash,
            LastModifiedAt = metadata.LastModifiedAt
        };
    }
}