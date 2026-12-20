using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace ColdArchiver.Data.BackupCatalog.Entities;

public class Backup
{
    public Backup()
    {
        Id = Guid.NewGuid();
    }
    
    [Key]
    public Guid Id { get; set; }
    
    [Required]
    public long BackupNumber { get; set; }
    
    [Required]
    public Instant CreationDate { get; set; }
}