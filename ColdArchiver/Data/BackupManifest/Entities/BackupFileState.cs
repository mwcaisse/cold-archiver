using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace ColdArchiver.Data.BackupManifest.Entities;

/// <summary>
/// Tracks all of the files that existed on disc at the point of taking this backup
/// </summary>
public class BackupFileState
{
    
    public BackupFileState()
    {
        Id = Guid.NewGuid();
    }
    
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    public string Path { get; set; }
    
    [Required]
    public long SizeBytes { get; set; }
    
    [Required]
    public string Sha256Hash { get; set; }
    
    
    [Required]
    public Instant LastModifiedAt { get; set; }
    
}