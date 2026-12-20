using NodaTime;

namespace ColdArchiver.Models;

/// <summary>
/// This is the manifest
/// </summary>
public class DirectoryManifest
{
    /// <summary>
    /// The files in the directory (recursive)
    /// </summary>
    public required List<FileManifest> Files { get; set; }
}

public class FileManifest
{
    public string Path { get; set; }
    
    public long SizeBytes { get; set; }
    
    public string Sha256Hash { get; set; }
    
    public Instant LastModifiedAt { get; set; }


    public static FileManifest FromFileMetadata(FileMetadata metadata, string relativeDirectory)
    {
        return new FileManifest()
        {
            Path = System.IO.Path.Combine(relativeDirectory, metadata.FileName),
            SizeBytes = metadata.SizeBytes,
            Sha256Hash = metadata.Sha256Hash,
            LastModifiedAt = metadata.LastModifiedAt
        };
    }
}

public enum ManifestDifferenceType
{
    Added = 1,
    Modified = 2,
    Removed = 3,
}

public class ManifestDifference
{
    
    public required string Path { get; set; }
    
    public required ManifestDifferenceType Type { get; set; }
    
}