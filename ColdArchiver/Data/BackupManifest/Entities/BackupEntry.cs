using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NodaTime;

namespace ColdArchiver.Data.BackupManifest.Entities;

public class BackupEntry
{

    public BackupEntry()
    {
        Id = Guid.NewGuid();
    }
    
    [Key]
    public Guid Id { get; set; }

    // Null when Type is removed as there is no file associated with an archive then
    [ForeignKey("BackupArchive")]
    public Guid? BackupArchiveId { get; set; }
    
    [Required]
    public string Path { get; set; }
    
    [Required]
    public BackupEntryType Type { get; set; }
    
    // Size, Hash, and LastModifiedAt, will be set for Added, and Modified files (not removed)
    public long? SizeBytes { get; set; }
    
    public string? Sha256Hash { get; set; }
    
    public Instant? LastModifiedAt { get; set; }
    
    public virtual BackupArchive? BackupArchive { get; set; }
    
}