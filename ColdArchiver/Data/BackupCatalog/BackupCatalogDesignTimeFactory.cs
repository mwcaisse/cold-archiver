using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ColdArchiver.Data.BackupCatalog;

public class BackupCatalogDesignTimeFactory : IDesignTimeDbContextFactory<BackupCatalogDbContext>
{
    public BackupCatalogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<BackupCatalogDbContext>()
            .UseSqlite("Data Source=design-time.sqlite")
            .Options;
        
        return new BackupCatalogDbContext(options);
    }
}