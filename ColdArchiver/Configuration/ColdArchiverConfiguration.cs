namespace ColdArchiver.Configuration;

public class ColdArchiverConfiguration
{
    public S3Configuration S3 { get; init; }
}

public class S3Configuration
{
    public string Endpoint  { get; init; }
    
    public string? Region { get; init; }
    
    public string Bucket { get; init; }
    
    public string? Prefix { get; init; }
}