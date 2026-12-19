
namespace ColdArchiver;

public class Program
{

    public static void Main(string[] args)
    {
        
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
     */
    
}