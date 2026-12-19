using System.IO.Compression;
using ColdArchiver.Models;

namespace ColdArchiver.Services;

public interface IBackupService
{
    void CreateBackupArchive(DirectoryManifest directoryManifest);
}

public class BackupService : IBackupService
{

    /// <summary>
    /// Given the directory manifest creates an archive of the directory
    ///
    ///  TODO: Probably want to switch this to a "BackupManifest" since not all files in a directroy will be backed up (if incremental
    ///     But perhaps that doesn't matter for this, will find out later
    /// 
    /// </summary>
    /// <param name="directoryManifest"></param>
    public void CreateBackupArchive(DirectoryManifest directoryManifest)
    {
        var metadataDirectory = Path.Combine(directoryManifest.Path, ManifestBuilder.ColdArchiverMetadataDirectoryName);
        var archivePath = Path.Combine(metadataDirectory, "backup.zip");
        
        // Ensure the metadata directory exists
        Directory.CreateDirectory(metadataDirectory);

        using var zip = ZipFile.Open(archivePath, ZipArchiveMode.Create);

        foreach (var file in directoryManifest.Files)
        {
            var absolutePath = Path.Combine(directoryManifest.Path, file.Path);
            
            zip.CreateEntryFromFile(absolutePath, file.Path, CompressionLevel.Optimal);
        }
    }
    
}