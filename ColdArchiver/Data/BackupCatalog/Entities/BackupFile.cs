using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ColdArchiver.Data.BackupCatalog.Entities;

public class BackupFile
{
    public BackupFile()
    {
        Id = Guid.NewGuid();
    }
    
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    [ForeignKey("Backup")]
    public Guid BackupId { get; set; }
    
    [Required]
    public string S3Path { get; set; }
    
    [Required]
    public BackupFileType Type { get; set; }
    
    // Nullable size catalog row can't contain its own size
    public long? SizeBytes { get; set; }
    
    // Nullable size catalog row can't contain its own hash
    public string? Sha256Hash { get; set; }
    
    
    public virtual Backup Backup { get; set; }
    
}