using ColdArchiver.Data.BackupCatalog;
using ColdArchiver.Data.BackupCatalog.Entities;
using ColdArchiver.Models;
using ColdArchiver.Utils;
using Microsoft.EntityFrameworkCore;
using NodaTime;

namespace ColdArchiver.Services;

public interface IBackupCatalogService
{
    
    FileMetadata UpdateCatalog(BackupCatalog catalog);
    
}

public class BackupCatalogService : IBackupCatalogService
{
    
    private IClock _clock;

    public BackupCatalogService(IClock clock)
    {
        _clock = clock;
    }
    
    public FileMetadata UpdateCatalog(BackupCatalog catalog)
    {
        using (var dbContext = CreateDbContextForBackupManifest(catalog.BackupCatalogDb.LocalPath))
        {
            var backup = new Backup()
            {
                BackupNumber = catalog.BackupNumber,
                CreationDate = _clock.GetCurrentInstant()
            };
            dbContext.Add(backup);


            var backupFiles = new List<BackupFile>()
            {
                CreateFromCatalogFile(catalog.BackupCatalogDb, backup, BackupFileType.Catalog),
                CreateFromCatalogFile(catalog.BackupArchive, backup, BackupFileType.Archive),
                CreateFromCatalogFile(catalog.BackupManifestDb, backup, BackupFileType.Manifest),
            };
            dbContext.AddRange(backupFiles);
        
            dbContext.SaveChanges();
        }
        
        return FileUtils.GetFileMetadata(catalog.BackupCatalogDb.LocalPath);
    }

    private BackupCatalogDbContext CreateDbContextForBackupManifest(string manifestPath)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BackupCatalogDbContext>();
        optionsBuilder.UseSqlite($"Data Source={manifestPath};Pooling=False");

        var dbContext = new BackupCatalogDbContext(optionsBuilder.Options);
        
        dbContext.Database.Migrate();
        // Set the journal mode, so we stay a single self-contained .sqlite file
        dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=DELETE;");

        return dbContext;
    }

    private static BackupFile CreateFromCatalogFile(BackupCatalogFile catalogFile, Backup backup, BackupFileType type)
    {
        return new BackupFile()
        {
            Backup = backup,
            BackupId = backup.Id,
            Type = type,

            Sha256Hash = catalogFile.Sha256Hash,
            SizeBytes = catalogFile.SizeBytes,
            S3Path = catalogFile.S3Path
        };
    }
}