using ColdArchiver.Models;
using ColdArchiver.Services;
using NodaTime;

namespace ColdArchiver.Tests.Services;

public class ManifestBuilderTests
{
    
    public class DiffManifestsTests
    {

        private static ManifestBuilder CreateSubject()
        {
            return new ManifestBuilder(SystemClock.Instance);
        }

        [Fact]
        public void TestIdenticalManifests__ReturnNoChanges()
        {
            var subject = CreateSubject();

            var manifest = new DirectoryManifest()
            {
                Path = "/opt/test/",
                Files = new List<FileManifest>()
                {
                    new FileManifest()
                    {
                        Sha256Hash = Guid.NewGuid().ToString(),
                        FileName = "picture_1.jpg",
                        LastModifiedAt = NodaTime.SystemClock.Instance.GetCurrentInstant(),
                        RelativeDirectory = "",
                        SizeBytes = 10
                    },
                    new FileManifest()
                    {
                        Sha256Hash = Guid.NewGuid().ToString(),
                        FileName = "picture_2.jpg",
                        LastModifiedAt = NodaTime.SystemClock.Instance.GetCurrentInstant(),
                        RelativeDirectory = "",
                        SizeBytes = 10
                    }
                }
            };
            
            var differences = subject.DiffManifests(manifest, manifest);
            
            Assert.Empty(differences);
        }

        [Fact]
        public void TestDetectModifiedFiles()
        {
            var subject = CreateSubject();

            var old = new DirectoryManifest()
            {
                Path = "/opt/test/",
                Files = [
                    new FileManifest()
                    {
                        Sha256Hash = Guid.NewGuid().ToString(),
                        FileName = "picture_1.jpg",
                        LastModifiedAt = NodaTime.SystemClock.Instance.GetCurrentInstant(),
                        RelativeDirectory = "",
                        SizeBytes = 10
                    }
                ]
            };

            var current = new DirectoryManifest()
            {
                Path = "/opt/test/",
                Files =
                [
                    new FileManifest()
                    {
                        Sha256Hash = Guid.NewGuid().ToString(),
                        FileName = "picture_1.jpg",
                        LastModifiedAt = NodaTime.SystemClock.Instance.GetCurrentInstant(),
                        RelativeDirectory = "",
                        SizeBytes = 10
                    }
                ]
            };

            var differences = subject.DiffManifests(old, current).ToList();
            Assert.True(differences.Count == 1);

            var difference = differences.First();
            Assert.Equal(ManifestDifferenceType.Modified, difference.Type);
            Assert.Equal("picture_1.jpg", difference.Path);
        }
        
        [Fact]
        public void TestDetectDeletedFiles()
        {
            var subject = CreateSubject();

            var old = new DirectoryManifest()
            {
                Path = "/opt/test/",
                Files = [
                    new FileManifest()
                    {
                        Sha256Hash = Guid.NewGuid().ToString(),
                        FileName = "picture_1.jpg",
                        LastModifiedAt = NodaTime.SystemClock.Instance.GetCurrentInstant(),
                        RelativeDirectory = "",
                        SizeBytes = 10
                    }
                ]
            };

            var current = new DirectoryManifest()
            {
                Path = "/opt/test/",
                Files =
                [
                ]
            };

            var differences = subject.DiffManifests(old, current).ToList();
            Assert.True(differences.Count == 1);

            var difference = differences.First();
            Assert.Equal(ManifestDifferenceType.Removed, difference.Type);
            Assert.Equal("picture_1.jpg", difference.Path);
        }
        
        [Fact]
        public void TestDetectAddedFiles()
        {
            var subject = CreateSubject();

            var old = new DirectoryManifest()
            {
                Path = "/opt/test/",
                Files = [ ]
            };
            
            var current = new DirectoryManifest()
            {
                Path = "/opt/test/",
                Files = [
                    new FileManifest()
                    {
                        Sha256Hash = Guid.NewGuid().ToString(),
                        FileName = "picture_1.jpg",
                        LastModifiedAt = NodaTime.SystemClock.Instance.GetCurrentInstant(),
                        RelativeDirectory = "",
                        SizeBytes = 10
                    }
                ]
            };

           

            var differences = subject.DiffManifests(old, current).ToList();
            Assert.True(differences.Count == 1);

            var difference = differences.First();
            Assert.Equal(ManifestDifferenceType.Added, difference.Type);
            Assert.Equal("picture_1.jpg", difference.Path);
        }
        
    }
    
}