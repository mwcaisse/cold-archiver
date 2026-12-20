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
    
    private const string BackupCatalogFileName = "catalog.sqlite";
    private const string BackupArchiveFileName = "backup.zip";
    private const string BackupManifestFileName = "backup.sqlite";

    private readonly IManifestBuilder _manifestBuilder;

    public BackupService(IManifestBuilder manifestBuilder)
    {
        _manifestBuilder = manifestBuilder;
    }

    public BackupResult PerformBackup(string directory)
    {
        var manifest = _manifestBuilder.BuildDirectoryManifest(directory);
        var previousManifestExists = PreviousBackupExist(directory);
        var previousBackupManifest = previousManifestExists ? LoadPreviousBackupManifest(directory) : null;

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
        var previousBackupFilePath = Path.Combine(directory, ManifestBuilder.ColdArchiverMetadataDirectoryName, "backup.zip");
        if (File.Exists(previousBackupFilePath))
        {
            // TODO: This shouldn't exist anyway, since once we upload to S3 we'll delete the zip file whne we are done,
            //  but for now we just leave it there
            File.Delete(previousBackupFilePath);
        }

        var manifestDifferences = _manifestBuilder.DiffManifests(originalManifest, manifest).ToList();
        var backupArchiveMetadata = CreateBackupArchive(directory, manifestDifferences);
        var backupManifestMetadata = _manifestBuilder.CreateBackupManifestDatabase(directory, 
            (previousBackupManifest?.BackupNumber ?? 0) + 1,
            manifest,
            manifestDifferences, backupArchiveMetadata);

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

    private string GetPreviousManifestPath(string directory)
    {
        return Path.Combine(directory, ManifestBuilder.ColdArchiverMetadataDirectoryName, PreviousBackupManifestFileName);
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
    private FileMetadata CreateBackupArchive(string directoryPath, IEnumerable<ManifestDifference> manifestDifferences)
    {
        var metadataDirectory = Path.Combine(directoryPath, ManifestBuilder.ColdArchiverMetadataDirectoryName);
        var archivePath = Path.Combine(metadataDirectory, "backup.zip");

        // Ensure the metadata directory exists
        Directory.CreateDirectory(metadataDirectory);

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
                LocalPath = Path.Combine(backupDirectory, BackupCatalogFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}-catalog.sqlite")
            },
            BackupManifestDb = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(backupDirectory, BackupManifestFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}-manifest.sqlite")
            },
            BackupArchive = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(backupDirectory, BackupArchiveFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}.zip")
            }
            
        };
    }
}