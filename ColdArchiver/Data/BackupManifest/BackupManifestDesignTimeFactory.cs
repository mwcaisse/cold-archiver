using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ColdArchiver.Data.BackupManifest;

public class BackupManifestDesignTimeFactory : IDesignTimeDbContextFactory<BackupManifestDbContext>
{
    public BackupManifestDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BackupManifestDbContext>()
            .UseSqlite("Data Source=design-time.sqlite")
            .Options;
        
        return new BackupManifestDbContext(options);
    }
}