using System.IO.Compression;
using ColdArchiver.Models;
using ColdArchiver.Utils;

namespace ColdArchiver.Services;

public interface IBackupService
{
    BackupResult PerformBackup(string directory);
}

public class BackupService : IBackupService
{
    // TODO: Maybe move this constant into ManifestBuilder as well? or consolidate / figure out where these should live
    private const string PreviousBackupManifestFileName = "backup.sqlite";
    
    public const string ColdArchiverMetadataDirectoryName = ".coldarchiver";
    
    private const string BackupCatalogFileName = "catalog.sqlite";
    private const string BackupArchiveFileName = "backup.zip";
    private const string BackupManifestFileName = "backup.sqlite";

    private readonly IManifestBuilder _manifestBuilder;

    private readonly IBackupCatalogService _backupCatalogService;

    public BackupService(IManifestBuilder manifestBuilder, IBackupCatalogService backupCatalogService)
    {
        _manifestBuilder = manifestBuilder;
        _backupCatalogService = backupCatalogService;
    }

    public BackupResult PerformBackup(string directory)
    {
        // Ensure the metadata directory exists
        var metadataDirectory = GetMetadataDirectoryPath(directory);
        Directory.CreateDirectory(metadataDirectory);
        
        var manifest = _manifestBuilder.BuildDirectoryManifest(directory);
        var previousManifestExists = PreviousBackupExist(directory);
        var previousBackupManifest = previousManifestExists ? LoadPreviousBackupManifest(directory) : null;

        var catalog = BuildCatalogForBackup(directory, (previousBackupManifest?.BackupNumber ?? 0) + 1);

        var originalManifest = previousBackupManifest?.DirectoryManifest ?? new DirectoryManifest()
        {
            Files = []
        };

        // If the previous manifest exists, we move it over to a .old file and create our new one
        //  TODO: restore it if our backup fails, otherwise delete it
        if (previousManifestExists)
        {
            var previousManifestPath = GetPreviousManifestPath(directory);
            var backupPreviousManifestPath = $"{previousManifestPath}.old";
            File.Move(previousManifestPath, backupPreviousManifestPath);
        }

        //Check for a previous backup zip as well
        var previousBackupFilePath = Path.Combine(directory, ColdArchiverMetadataDirectoryName, "backup.zip");
        if (File.Exists(previousBackupFilePath))
        {
            // TODO: This shouldn't exist anyway, since once we upload to S3 we'll delete the zip file when we are done,
            //  but for now we just leave it there
            File.Delete(previousBackupFilePath);
        }

        var manifestDifferences = _manifestBuilder.DiffManifests(originalManifest, manifest).ToList();
        var backupArchiveMetadata = CreateBackupArchive(directory,  catalog.BackupArchive.LocalPath, manifestDifferences);
        var backupManifestMetadata = _manifestBuilder.CreateBackupManifestDatabase(catalog.BackupManifestDb.LocalPath, 
            catalog.BackupNumber,
            manifest,
            manifestDifferences, backupArchiveMetadata);

        // Update the catalog with the hash + size of the manifest + backup archive
        catalog.BackupArchive.UpdateSizeAndHash(backupArchiveMetadata);
        catalog.BackupManifestDb.UpdateSizeAndHash(backupManifestMetadata);

        var catalogMetadata = _backupCatalogService.UpdateCatalog(catalog);
        catalog.BackupCatalogDb.UpdateSizeAndHash(catalogMetadata);
        
        // TODO: here we upload our stuff to S3
        
        if (previousManifestExists)
        {
            var previousManifestBackupPath = GetPreviousManifestPath(directory) + ".old";
            File.Delete(previousManifestBackupPath);
        }
        
        return new BackupResult()
        {
            ArchiveMetadata = backupArchiveMetadata,
            ManifestMetadata = backupManifestMetadata,
        };
    }

    private string GetMetadataDirectoryPath(string directory)
    {
        return Path.Combine(directory, ColdArchiverMetadataDirectoryName);
    }
    
    private string GetPreviousManifestPath(string directory)
    {
        return Path.Combine(GetMetadataDirectoryPath(directory), PreviousBackupManifestFileName);
    }

    private bool PreviousBackupExist(string directory)
    {
        return File.Exists(GetPreviousManifestPath(directory));
    }

    private PreviousBackupManifest LoadPreviousBackupManifest(string directory)
    {
        return _manifestBuilder.LoadDirectoryManifestFromBackupManifest(GetPreviousManifestPath(directory));
    }


    /// <summary>
    /// Given the directory manifest creates an archive of the directory
    /// 
    /// </summary>
    private FileMetadata CreateBackupArchive(string directoryPath, string archivePath, IEnumerable<ManifestDifference> manifestDifferences)
    {
        using (var zip = ZipFile.Open(archivePath, ZipArchiveMode.Create))
        {
            foreach (var entry in manifestDifferences)
            {
                if (entry.Type == ManifestDifferenceType.Removed)
                {
                    // If the entry was removed we don't need to add it to the backup
                    continue;
                }

                var absolutePath = Path.Combine(directoryPath, entry.Path);
                zip.CreateEntryFromFile(absolutePath, entry.Path, CompressionLevel.Optimal);
            }
        }

        ;

        return FileUtils.GetFileMetadata(archivePath);
    }

    private string GetBaseS3PathForBackup()
    {
        // TODO: we'll need to populate this at some point 
        return "backups";
    }

    private BackupCatalog BuildCatalogForBackup(string backupDirectory, long backupNumber)
    {
        var s3Base = GetBaseS3PathForBackup();
        
        return new BackupCatalog()
        {
            BackupNumber = backupNumber,
            BackupCatalogDb = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(GetMetadataDirectoryPath(backupDirectory), BackupCatalogFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}-catalog.sqlite")
            },
            BackupManifestDb = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(GetMetadataDirectoryPath(backupDirectory), BackupManifestFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}-manifest.sqlite")
            },
            BackupArchive = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(GetMetadataDirectoryPath(backupDirectory), BackupArchiveFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}.zip")
            }
        };
    }
}