using NodaTime;

namespace ColdArchiver.Models;

public class FileMetadata
{
    public string AbsolutePath { get; set; }
    
    public string FileName { get; set; }
    
    public long SizeBytes { get; set; }
    
    public Instant LastModifiedAt { get; set; }
    
    public string Sha256Hash { get; set; }
}