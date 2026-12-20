using ColdArchiver.Data.BackupManifest;
using ColdArchiver.Data.BackupManifest.Entities;
using ColdArchiver.Models;
using ColdArchiver.Utils;
using Microsoft.EntityFrameworkCore;
using NodaTime;

namespace ColdArchiver.Services;

public interface IManifestBuilder
{
    DirectoryManifest BuildDirectoryManifest(string directoryPath);

    IEnumerable<ManifestDifference> DiffManifests(DirectoryManifest original, DirectoryManifest current);

    FileMetadata CreateBackupManifestDatabase(string backupRootPath, long backupNumber, DirectoryManifest currentManifest, IEnumerable<ManifestDifference> backupChanges,
        FileMetadata archiveMetadata);

    PreviousBackupManifest LoadDirectoryManifestFromBackupManifest(string backupManifestPath);
}

public class ManifestBuilder : IManifestBuilder
{

    private readonly IClock _clock;

    public ManifestBuilder(IClock clock)
    {
        _clock = clock;
    }
    
    public const string ColdArchiverMetadataDirectoryName = ".coldarchiver";

    private const string ManifestVersion = "v1";
    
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

    /// <summary>
    /// Diffs the original manifest against the current. Returns a list of changes that have occured in the current manifest
    /// </summary>
    /// <param name="original"></param>
    /// <param name="current"></param>
    /// <returns></returns>
    public IEnumerable<ManifestDifference> DiffManifests(DirectoryManifest original, DirectoryManifest current)
    {
        var originalManifestDictionary = original.Files.ToDictionary(x => x.Path, x => x);

        var changes = new List<ManifestDifference>();

        foreach (var file in current.Files)
        {
            if (originalManifestDictionary.TryGetValue(file.Path, out var originalManifest))
            {
                if (originalManifest.Sha256Hash != file.Sha256Hash)
                {
                    changes.Add(new ManifestDifference()
                    {
                        Path = file.Path,
                        Type = ManifestDifferenceType.Modified,
                    });
                }

                originalManifestDictionary.Remove(file.Path);
            }
            else
            {
                changes.Add(new ManifestDifference()
                {
                    Path = file.Path,
                    Type = ManifestDifferenceType.Added
                });
            }
        }

        foreach (var originalFile in originalManifestDictionary.Values)
        {
            changes.Add(new ManifestDifference()
            {
                Path = originalFile.Path,
                Type = ManifestDifferenceType.Removed
            });
        }
        
        return changes;
    }


    /// <summary>
    ///  Constructs the backup manifest (sql lite database) for the backup
    /// </summary>
    /// <param name="backupRootPath"></param>
    /// <param name="backupNumber"></param>
    /// <param name="currentManifest"></param>
    /// <param name="backupChanges"></param>
    /// <param name="archiveMetadata"></param>
    public FileMetadata CreateBackupManifestDatabase(
        string backupRootPath, 
        long backupNumber,
        DirectoryManifest currentManifest, 
        IEnumerable<ManifestDifference> backupChanges, 
        FileMetadata archiveMetadata)
    {
        var manifestPath = Path.Combine(backupRootPath, ColdArchiverMetadataDirectoryName, "backup.sqlite");
        using var dbContext = CreateDbContextForBackupManifest(manifestPath);

        var backupInfo = new BackupInfo()
        {
            BackupNumber = backupNumber,
            PreviousBackupNumber = backupNumber == 1 ? null : backupNumber - 1,
            CreationDate = _clock.GetCurrentInstant(),
            ManifestVersion = ManifestVersion,
        };
        dbContext.Add(backupInfo);

        var backupArchive = new BackupArchive()
        {
            FileName = archiveMetadata.FileName,
            Sha256Hash = archiveMetadata.Sha256Hash,
            SizeBytes = archiveMetadata.SizeBytes,
        };
        dbContext.Add(backupArchive);

        var currentManifestFiles = currentManifest.Files.ToDictionary(x => x.Path, x => x);
        
        var backupEntries = backupChanges.Select(x =>
        {
            currentManifestFiles.TryGetValue(x.Path, out var fileManifest);
            return new BackupEntry()
            {
                BackupArchiveId = backupArchive.Id,
                BackupArchive = backupArchive,

                Path = x.Path,
                Type = x.Type.ToBackupEntryType(),
                SizeBytes = fileManifest?.SizeBytes,
                Sha256Hash =  fileManifest?.Sha256Hash,
                LastModifiedAt = fileManifest?.LastModifiedAt,
            };
        });
        dbContext.AddRange(backupEntries);

        var backupFileState = currentManifest.Files.Select(x => new BackupFileState()
        {
            Path = x.Path,
            SizeBytes = x.SizeBytes,
            Sha256Hash = x.Sha256Hash,
            LastModifiedAt = x.LastModifiedAt,
        });
        dbContext.AddRange(backupFileState);
        
        dbContext.SaveChanges();

        return FileUtils.GetFileMetadata(manifestPath);
    }

    public PreviousBackupManifest LoadDirectoryManifestFromBackupManifest(string backupManifestPath)
    {
        using var dbContext = CreateDbContextForBackupManifest(backupManifestPath);

        var files = dbContext.BackupFileStates.AsNoTracking().Select(x => new FileManifest()
        {
            Path = x.Path,
            SizeBytes = x.SizeBytes,
            Sha256Hash = x.Sha256Hash,
            LastModifiedAt = x.LastModifiedAt,
        }).ToList();

        var backupInfo = dbContext.BackupInfos.AsNoTracking().SingleOrDefault();
        if (backupInfo == null)
        {
            throw new ColdArchiverException("Invalid backup manifest file. No BackupInfo row!");
        }

        return new PreviousBackupManifest()
        {
            BackupNumber = backupInfo.BackupNumber,
            DirectoryManifest = new DirectoryManifest()
            {
                Files = files,
            }
        };
    }

    private BackupManifestDbContext CreateDbContextForBackupManifest(string manifestPath)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BackupManifestDbContext>();
        optionsBuilder.UseSqlite($"Data Source={manifestPath};Pooling=False");
        
        var dbContext = new  BackupManifestDbContext(optionsBuilder.Options);

        dbContext.Database.Migrate();
        // Set the journal mode, so we stay a single self-contained .sqlite file
        dbContext.Database.ExecuteSqlRaw("PRAGMA journal_mode=DELETE;");
        
        return dbContext;
    }
}