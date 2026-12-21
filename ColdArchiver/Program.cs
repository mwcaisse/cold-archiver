
using ColdArchiver.Configuration;
using ColdArchiver.Services;
using ColdArchiver.Utils;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NodaTime;

namespace ColdArchiver;

public class Program
{

    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // Load up our configuration + credentials
        var configuration = ConfigurationLoader.LoadConfiguration("config.yaml");
        var credentials = ConfigurationLoader.LoadCredentials("credentials.yaml");
        
        builder.Services.AddSingleton(configuration);
        builder.Services.AddSingleton(credentials);
        
        builder.Services.AddSingleton<IClock>(SystemClock.Instance);
        
        builder.Services.AddTransient<IS3Client, S3Client>();
        builder.Services.AddTransient<IManifestBuilder, ManifestBuilder>();
        builder.Services.AddTransient<IBackupService, BackupService>();
        builder.Services.AddTransient<IBackupCatalogService, BackupCatalogService>();
        builder.Services.AddTransient<IBackupConfigurationService, BackupConfigurationService>();
        
        using var host = builder.Build();

        await RunAsync(host);
    }

    private static async Task RunAsync(IHost host)
    {
        using var scope = host.Services.CreateScope();

        var backupService = scope.ServiceProvider.GetRequiredService<IBackupService>();
        
        // TODO: It would be nice if we could inject all of the user's CLI parameters as a singleton into DI,
        //      that way each service could just load it up. That should be doable
        var res = await backupService.PerformBackup("/home/mitchell/programming/cold-archiver/test-data/");
        
        Console.WriteLine("Performed backup!");
        Console.WriteLine($"Manifest at: {res.ManifestMetadata.AbsolutePath}");
        Console.WriteLine($"Archive at: {res.ArchiveMetadata.AbsolutePath}");
    }
    
    /*
     *
     *  Want to archive a folder and upload it to S3
     *      Should also support incremental backups as well
     *          The first backup should include everything
     *          Then later backups will only include things that have changed since the previous backup
     * 
     *      We need to build a manifest or all of the files that are in the backup
     *          Should contain a hash of the file, modified date, and path to the file (relative to root folder)
     *          Manifest should be persisted to SQLLite
     *
     *      On S3 we store:
     *          The archive of the backup
     *          The manifest for the backup
     *          File that points to the latest backup
     *
     *          Need to have a list of all backups that we have stored on in S3.
     *              So we need to have a manifest for both each individual backup archive and a manifest
     *                  for all of the backups as a whole
     *
     *          Need to have a lock on S3, that stops two instances from uploading a backup to the same directory concurrently
     *
     *  We need to be able to restore a backup from scratch
     *      We pull down the base backup from S3, then extract it to target directory
     *          After extracting verify the manifest and the hash of all files
     *      We pull down the remaining files
     *          This is applied on top of the directory,
     *          Verify manifest + hash of all files
     *      Continue until there are no more backups remaining
     *
     *
     *
     *
     *  Start with:
     *      * Create manifest builder
     *      * Archiver
     *      * S3 service / uploader
     *
     *
     *  Manifest Schema
     *
     *  
     */
    
}