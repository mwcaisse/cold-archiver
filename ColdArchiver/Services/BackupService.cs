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

    private readonly IManifestBuilder _manifestBuilder;

    public BackupService(IManifestBuilder manifestBuilder)
    {
        _manifestBuilder = manifestBuilder;
    }

    public BackupResult PerformBackup(string directory)
    {
        var manifest = _manifestBuilder.BuildDirectoryManifest(directory);
        
        // TODO: Need to source the original manifest, but this works now for a first backup
        var originalManifest = new DirectoryManifest()
        {
            Path = directory,
            Files = []
        };
        var manifestDifferences = _manifestBuilder.DiffManifests(originalManifest, manifest).ToList();
        var backupArchiveMetadata = CreateBackupArchive(directory, manifestDifferences);
        var backupManifestMetadata = _manifestBuilder.CreateBackupManifestDatabase(manifest, manifestDifferences,  backupArchiveMetadata);

        return new BackupResult()
        {
            ArchiveMetadata = backupArchiveMetadata,
            ManifestMetadata = backupManifestMetadata,
        };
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
        };
        
        return FileUtils.GetFileMetadata(archivePath);
    }
    
}