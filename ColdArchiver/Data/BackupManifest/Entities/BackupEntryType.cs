using ColdArchiver.Models;

namespace ColdArchiver.Data.BackupManifest.Entities;

public enum BackupEntryType
{
    Added = 1,
    Modified = 2,
    Removed = 3,
}

public static class BackupEntryTypeExtensions
{
    public static BackupEntryType ToBackupEntryType(this ManifestDifferenceType manifestDifferenceType)
    {
        return manifestDifferenceType switch
        {
            ManifestDifferenceType.Added => BackupEntryType.Added,
            ManifestDifferenceType.Modified => BackupEntryType.Modified,
            ManifestDifferenceType.Removed => BackupEntryType.Removed,
            _ => throw new ArgumentOutOfRangeException(nameof(manifestDifferenceType), manifestDifferenceType, null)
        };
    }
}