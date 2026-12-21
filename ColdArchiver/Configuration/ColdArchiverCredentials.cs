namespace ColdArchiver.Configuration;

public class ColdArchiverCredentials
{
    public S3Credentials S3 { get; init; }
}

public class S3Credentials
{
    public string AccessKey { get; init; }
    
    public string SecretKey { get; init; }
}