using ColdArchiver.Models;
using ColdArchiver.Utils;

namespace ColdArchiver.Services;

public interface IManifestBuilder
{
    DirectoryManifest BuildDirectoryManifest(string directoryPath);
}

public class ManifestBuilder : IManifestBuilder
{
    public const string ColdArchiverMetadataDirectoryName = ".coldarchiver";
    
    /// <summary>
    /// Builds a manifest for the directory at the given path
    /// </summary>
    /// <param name="directoryPath"></param>
    /// <returns></returns>
    public DirectoryManifest BuildDirectoryManifest(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            throw new ColdArchiverException($"No directory exists at {directoryPath}");
        }

        var directoryInfo = new DirectoryInfo(directoryPath);
        var files = WalkDirectory(directoryInfo);

        var directoryFiles = new List<FileManifest>();
        foreach (var file in files)
        {
            var fileMetadata = FileUtils.GetFileMetadata(file);
            var relativePath = FileUtils.GetRelativePath(directoryPath, file.FullName);
            var relativeBase = Path.GetDirectoryName(relativePath) ?? string.Empty;

            directoryFiles.Add(FileManifest.FromFileMetadata(fileMetadata, relativeBase));
        }
        
        var manifest = new DirectoryManifest()
        {
            Path = directoryPath,
            Files = directoryFiles,
        };

        return manifest;
    }
    
    private IEnumerable<FileInfo> WalkDirectory(DirectoryInfo directory, bool isRoot = true)
    {
        foreach (var entry in directory.EnumerateFiles())
        {
            if (entry.LinkTarget is not null)
            {
                // skip symbolic links
                continue;
            }

            yield return entry;
        }

        foreach (var entry in directory.EnumerateDirectories())
        {
            if (entry.LinkTarget is not null)
            {
                // skip symbolic links
                continue;
            }
            
            if (isRoot && entry.Name.Equals(ColdArchiverMetadataDirectoryName, StringComparison.Ordinal))
            {
                // skip the .coldarchiver metadata directory
                continue;
            }

            foreach (var child in WalkDirectory(entry, false))
            {
                yield return child;
            }
        }
    }
}