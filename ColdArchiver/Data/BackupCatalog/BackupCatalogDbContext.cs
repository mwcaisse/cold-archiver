using ColdArchiver.Data.BackupCatalog.Entities;
using ColdArchiver.Data.Converters;
using Microsoft.EntityFrameworkCore;
using NodaTime;

namespace ColdArchiver.Data.BackupCatalog;

public class BackupCatalogDbContext : DbContext
{
  
    public DbSet<Backup> Backups { get; set; }
    
    public DbSet<BackupFile> BackupFiles { get; set; }
    
    public BackupCatalogDbContext(DbContextOptions<BackupCatalogDbContext> options) : base(options)
    {

    }
    
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<Instant>()
            .HaveConversion<InstantToStringConverter>();

        configurationBuilder.Properties<BackupFileType>()
            .HaveConversion<string>();
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Backup>()
            .HasIndex(x => x.BackupNumber)
            .IsUnique();
    }

}