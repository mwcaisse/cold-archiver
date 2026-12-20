using System.Security.Cryptography;
using ColdArchiver.Models;
using NodaTime;

namespace ColdArchiver.Utils;

public static class FileUtils
{

    /// <summary>
    /// Returns the SHA256 hash of the file at the given path
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    
    /// <summary>
    /// Returns the metadata for the file at the given path
    /// </summary>
    /// <param name="path"></param>
    /// <returns></returns>
    public static FileMetadata GetFileMetadata(string path)
    {
        return GetFileMetadata(new FileInfo(path));
    }

    public static FileMetadata GetFileMetadata(FileInfo fileInfo)
    {
        return new FileMetadata()
        {
            AbsolutePath = fileInfo.FullName,
            FileName = fileInfo.Name,
            SizeBytes = fileInfo.Length,
            LastModifiedAt = Instant.FromDateTimeUtc(fileInfo.LastWriteTimeUtc),
            Sha256Hash = HashFile(fileInfo.FullName)
        };
    }

    /// <summary>
    /// Determines the path of path relative to basePath
    /// </summary>
    /// <param name="basePath"></param>
    /// <param name="path"></param>
    /// <returns></returns>
    public static string GetRelativePath(string basePath, string path)
    {
        return Path.GetRelativePath(basePath, path);
    }
    
}