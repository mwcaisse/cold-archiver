using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace ColdArchiver.Data.BackupManifest.Entities;

public class BackupInfo
{

    public BackupInfo()
    {
        Id = Guid.NewGuid();
    }
    
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    public long BackupNumber { get; set; }
    
    public long? PreviousBackupNumber { get; set; }
    
    public Instant CreationDate { get; set; }
    
    [Required]
    [StringLength(250)]
    public string ManifestVersion { get; set; }
}