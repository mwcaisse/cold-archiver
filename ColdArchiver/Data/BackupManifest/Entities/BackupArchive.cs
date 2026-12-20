using System.ComponentModel.DataAnnotations;

namespace ColdArchiver.Data.BackupManifest.Entities;

public class BackupArchive
{

    public BackupArchive()
    {
        Id = Guid.NewGuid();
    }
    
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    public string FileName { get; set; }
    
    [Required]
    public string Sha256Hash { get; set; }
    
    [Required]
    public long SizeBytes { get; set; }
    
}