using ColdArchiver.Configuration;
using ColdArchiver.Utils;
using Minio;
using Minio.DataModel.Args;

namespace ColdArchiver.Services;

public interface IS3Client
{
    Task CheckBucketAccessAsync(CancellationToken cancellationToken = default);
    
    Task UploadFileAsync(
        string localPath,
        string objectKey,
        string contentType,
        CancellationToken cancellationToken = default);

    Task UploadFileAsync(
        Stream data,
        long dataLength,
        string objectKey,
        string contentType,
        CancellationToken cancellationToken = default);
}

public class S3Client : IS3Client
{

    private readonly ColdArchiverConfiguration _configuration;
    private readonly ColdArchiverCredentials _credentials;
    
    private readonly IMinioClient _client;

    public S3Client(ColdArchiverConfiguration configuration, ColdArchiverCredentials credentials)
    {
        _configuration = configuration;
        _credentials = credentials;

        _client = new MinioClient()
            .WithEndpoint(_configuration.S3.Endpoint)
            .WithCredentials(_credentials.S3.AccessKey, _credentials.S3.SecretKey)
            .WithSSL();

        if (!string.IsNullOrWhiteSpace(_configuration.S3.Region))
        {
            _client = _client.WithRegion(_configuration.S3.Region);
        }

        _client = _client.Build();
    }

    /// <summary>
    /// Checks that we have access to the bucket -- should sus out any credential / config errors and hopefully give a helpful error message
    /// </summary>
    /// <param name="cancellationToken"></param>
    public async Task CheckBucketAccessAsync(CancellationToken cancellationToken = default)
    {
        var args = new BucketExistsArgs()
            .WithBucket(_configuration.S3.Bucket);
        
        var exists = await _client.BucketExistsAsync(args, cancellationToken);

        if (!exists)
        {
            throw new ColdArchiverException($"Configured S3 bucket {_configuration.S3.Bucket} was not found.");
        }
    }
    
    public async Task UploadFileAsync(
        string localPath,
        string objectKey,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var uploadArgs = new PutObjectArgs()
            .WithBucket(_configuration.S3.Bucket)
            .WithObject(objectKey)
            .WithFileName(localPath)
            .WithContentType(contentType);
        
        await _client.PutObjectAsync(uploadArgs, cancellationToken);
    }

    public async Task UploadFileAsync(
        Stream data,
        long dataLength,
        string objectKey,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var uploadArgs = new PutObjectArgs()
            .WithBucket(_configuration.S3.Bucket)
            .WithObject(objectKey)
            .WithStreamData(data)
            .WithObjectSize(dataLength)
            .WithContentType(contentType);
        
        await _client.PutObjectAsync(uploadArgs, cancellationToken);
    }
}
