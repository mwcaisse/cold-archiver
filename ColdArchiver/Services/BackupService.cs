using System.IO.Compression;
using System.Text;
using ColdArchiver.Configuration;
using ColdArchiver.Data.BackupCatalog.Entities;
using ColdArchiver.Models;
using ColdArchiver.Utils;

namespace ColdArchiver.Services;

public interface IBackupService
{
    Task<BackupResult> PerformBackup(string directory, CancellationToken cancellationToken = default);
}

public class BackupService : IBackupService
{
    // TODO: Maybe move this constant into ManifestBuilder as well? or consolidate / figure out where these should live
    private const string PreviousBackupManifestFileName = "backup.sqlite";
    
    private const string BackupCatalogFileName = "catalog.sqlite";
    private const string BackupArchiveFileName = "backup.zip";
    private const string BackupManifestFileName = "backup.sqlite";

    private readonly ColdArchiverConfiguration _coldArchiverConfiguration;
    
    private readonly IManifestBuilder _manifestBuilder;
    private readonly IBackupCatalogService _backupCatalogService;
    private readonly IBackupConfigurationService _backupConfigurationService;
    private readonly IS3Client _s3Client;

    public BackupService(
        IManifestBuilder manifestBuilder,
        IBackupCatalogService backupCatalogService,
        IBackupConfigurationService backupConfigurationService,
        ColdArchiverConfiguration coldArchiverConfiguration,
        IS3Client s3Client
    )
    {
        _manifestBuilder = manifestBuilder;
        _backupCatalogService = backupCatalogService;
        _backupConfigurationService = backupConfigurationService;
        _coldArchiverConfiguration = coldArchiverConfiguration;
        _s3Client = s3Client;
    }
    
    public async Task<BackupResult> PerformBackup(string directory, CancellationToken cancellationToken = default)
    {
        // Ensure the metadata directory exists
        var metadataDirectory = GetMetadataDirectoryPath(directory);
        Directory.CreateDirectory(metadataDirectory);
        
        var backupConfig = LoadConfiguration(directory);
        
        var manifest = _manifestBuilder.BuildDirectoryManifest(directory);
        var previousManifestExists = PreviousBackupExist(directory);
        var previousBackupManifest = previousManifestExists ? LoadPreviousBackupManifest(directory) : null;

        var catalog = BuildCatalogForBackup(directory, backupConfig, (previousBackupManifest?.BackupNumber ?? 0) + 1);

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
        var previousBackupFilePath = Path.Combine(directory, Constants.ColdArchiverMetadataDirectoryName, "backup.zip");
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

        await UploadToS3(catalog);
        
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

    private BackupConfiguration LoadConfiguration(string directory)
    {
        var config = _backupConfigurationService.Load(directory);
        if (config == null)
        {
            // We shall create one, default name to the name of hte directory
            //  TODO: At some point allow the user to pass this in via CLI args
            var targetName = Path.GetFileName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)));
            config = new BackupConfiguration()
            {
                Name = targetName,
            };
            _backupConfigurationService.Save(directory, config);
        }

        return config;
    }

    private string GetMetadataDirectoryPath(string directory)
    {
        return Path.Combine(directory, Constants.ColdArchiverMetadataDirectoryName);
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

        return FileUtils.GetFileMetadata(archivePath);
    }

    private async Task UploadToS3(BackupCatalog backupCatalog)
    {
        // verify we can actually talk to S3
        // TODO: Maybe move this up early, but yolo for now
        await _s3Client.CheckBucketAccessAsync();
        
        await _s3Client.UploadFileAsync(backupCatalog.BackupArchive.LocalPath, backupCatalog.BackupArchive.S3Path, Constants.MimeTypeZip);
        await _s3Client.UploadFileAsync(backupCatalog.BackupCatalogDb.LocalPath, backupCatalog.BackupCatalogDb.S3Path, Constants.MimeTypeSqlite);
        await _s3Client.UploadFileAsync(backupCatalog.BackupManifestDb.LocalPath, backupCatalog.BackupManifestDb.S3Path, Constants.MimeTypeSqlite);
        
        //then also upload our hash file
        var hashBytes = Encoding.ASCII.GetBytes(backupCatalog.BackupCatalogDb.Sha256Hash! + "\n");
        using var hashStream = new MemoryStream(hashBytes);

        var hashFileS3Path = $"{backupCatalog.BackupCatalogDb.S3Path}.sha256";
        await _s3Client.UploadFileAsync(hashStream, hashStream.Length, hashFileS3Path, Constants.MimeTypeHash);
    }

    private string GetBaseS3PathForBackup(BackupConfiguration backupConfiguration)
    {
        // TODO: Create an S3 path class so we can manipulate S3 paths easily
        return Path.Combine(_coldArchiverConfiguration.S3.Prefix ?? "", backupConfiguration.Name);
    }

    private BackupCatalog BuildCatalogForBackup(string backupDirectory, BackupConfiguration backupConfiguration, long backupNumber)
    {
        var s3Base = GetBaseS3PathForBackup(backupConfiguration);
        
        return new BackupCatalog()
        {
            BackupNumber = backupNumber,
            BackupCatalogDb = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(GetMetadataDirectoryPath(backupDirectory), BackupCatalogFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}", $"backup-{backupNumber:D6}-catalog.sqlite")
            },
            BackupManifestDb = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(GetMetadataDirectoryPath(backupDirectory), BackupManifestFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}", $"backup-{backupNumber:D6}-manifest.sqlite")
            },
            BackupArchive = new BackupCatalogFile()
            {
                LocalPath = Path.Combine(GetMetadataDirectoryPath(backupDirectory), BackupArchiveFileName),
                S3Path = Path.Combine(s3Base, $"backup-{backupNumber:D6}", $"backup-{backupNumber:D6}.zip")
            }
        };
    }
}