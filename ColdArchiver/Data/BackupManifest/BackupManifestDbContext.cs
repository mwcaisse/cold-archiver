using ColdArchiver.Data.BackupManifest.Entities;
using ColdArchiver.Data.Converters;
using Microsoft.EntityFrameworkCore;
using NodaTime;

namespace ColdArchiver.Data.BackupManifest;

public class BackupManifestDbContext : DbContext
{
    
    public DbSet<BackupInfo> BackupInfos { get; set; }
    
    public DbSet<BackupArchive> BackupArchives { get; set; }
    
    public DbSet<BackupEntry> BackupEntries { get; set; }
    
    public DbSet<BackupFileState> BackupFileStates { get; set; }
    
    public BackupManifestDbContext(DbContextOptions<BackupManifestDbContext> options) : base(options)
    {

    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<Instant>()
            .HaveConversion<InstantToStringConverter>();

        configurationBuilder.Properties<BackupEntryType>()
            .HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        
    }
}