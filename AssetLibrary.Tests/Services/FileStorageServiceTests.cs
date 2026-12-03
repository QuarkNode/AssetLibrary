using AssetLibrary.Services.Models;
using AssetLibrary.Services.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class FileStorageServiceTests
    {
        private string webRootPath = null!;
        private Mock<ILogger<FileStorageService>> loggerMock = null!;
        private FileStorageService service = null!;

        [SetUp]
        public void SetUp()
        {
            webRootPath = Path.Combine(Path.GetTempPath(), "AssetLibraryTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(webRootPath);
            Mock<IWebHostEnvironment> environmentMock = new();
            environmentMock.SetupGet(environment => environment.WebRootPath).Returns(webRootPath);
            loggerMock = new Mock<ILogger<FileStorageService>>();
            service = new FileStorageService(environmentMock.Object, loggerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(webRootPath))
            {
                Directory.Delete(webRootPath, recursive: true);
            }
        }

        [Test]
        public async Task IsValidThumbnailAsync_ReturnsTrueForPngSignatureAndRestoresStreamPosition()
        {
            byte[] data = { 9, 8, 137, 80, 78, 71, 13, 10, 26, 10, 1, 2 };
            using MemoryStream stream = new(data);
            stream.Position = 2;
            ThumbnailUpload thumbnail = new()
            {
                Content = stream,
                FileName = "image.PNG",
                Length = data.Length
            };

            bool result = await service.IsValidThumbnailAsync(thumbnail);

            Assert.That(result, Is.True);
            Assert.That(stream.Position, Is.EqualTo(2));
        }

        [Test]
        public async Task IsValidThumbnailAsync_ReturnsFalseForInvalidDataOrMetadata()
        {
            Assert.That(await service.IsValidThumbnailAsync(null), Is.False);

            using MemoryStream wrongSignature = new(new byte[8]);
            Assert.That(await service.IsValidThumbnailAsync(new ThumbnailUpload
            {
                Content = wrongSignature,
                FileName = "image.png",
                Length = 8
            }), Is.False);

            using MemoryStream png = new(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            Assert.That(await service.IsValidThumbnailAsync(new ThumbnailUpload
            {
                Content = png,
                FileName = "image.jpg",
                Length = 8
            }), Is.False);
            Assert.That(await service.IsValidThumbnailAsync(new ThumbnailUpload
            {
                Content = png,
                FileName = "image.png",
                Length = 0
            }), Is.False);
            Assert.That(await service.IsValidThumbnailAsync(new ThumbnailUpload
            {
                Content = png,
                FileName = "image.png",
                Length = 5 * 1024 * 1024 + 1
            }), Is.False);
        }

        [Test]
        public void GetPhysicalPath_ReturnsNullForBlankOrEscapingPaths()
        {
            Assert.That(service.GetPhysicalPath(" "), Is.Null);
            Assert.That(service.GetPhysicalPath("../outside.txt"), Is.Null);
            Assert.That(service.GetPhysicalPath("nested/../../outside.txt"), Is.Null);
        }

        [Test]
        public void GetPhysicalPath_ResolvesPathInsideWebRoot()
        {
            string result = service.GetPhysicalPath("uploads/file.obj")!;

            Assert.That(result, Is.EqualTo(Path.GetFullPath(Path.Combine(webRootPath, "uploads", "file.obj"))));
        }

        [Test]
        public void DeleteFile_ReturnsFalseAndLogsWarningForInvalidPath()
        {
            Assert.That(service.DeleteFile("../outside.txt"), Is.False);

            loggerMock.Verify(logger => logger.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("invalid path")),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
        }

        [Test]
        public void DeleteFile_ReturnsTrueWhenFileDoesNotExist()
        {
            Assert.That(service.DeleteFile("uploads/missing.obj"), Is.True);
        }

        [Test]
        public void DeleteFile_RemovesExistingFile()
        {
            string relativePath = "uploads/delete-me.obj";
            string physicalPath = Path.Combine(webRootPath, "uploads", "delete-me.obj");
            Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);
            File.WriteAllText(physicalPath, "test");

            bool result = service.DeleteFile(relativePath);

            Assert.That(result, Is.True);
            Assert.That(File.Exists(physicalPath), Is.False);
        }

        [Test]
        public async Task SaveAsync_FormFile_CreatesFileAndReturnsNormalizedUniquePath()
        {
            byte[] bytes = { 1, 2, 3, 4 };
            Mock<IFormFile> fileMock = new();
            fileMock.SetupGet(file => file.FileName).Returns("Model.OBJ");
            fileMock.Setup(file => file.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
                .Returns<Stream, CancellationToken>(async (stream, cancellationToken) =>
                    await stream.WriteAsync(bytes, cancellationToken));

            string relativePath = await service.SaveAsync(fileMock.Object, "assets/7");
            string physicalPath = Path.Combine(webRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            Assert.That(relativePath, Does.StartWith("/uploads/assets/7/"));
            Assert.That(relativePath, Does.EndWith(".obj"));
            Assert.That(relativePath, Does.Not.Contain("\\"));
            Assert.That(File.ReadAllBytes(physicalPath), Is.EqualTo(bytes));
        }

        [Test]
        public async Task SaveAsync_Stream_CreatesFileUsingBasenameAndLowercaseExtension()
        {
            byte[] bytes = { 5, 6, 7 };
            using MemoryStream stream = new(bytes);

            string relativePath = await service.SaveAsync(stream, "nested/Preview.PNG", "projects/3/thumbnails");
            string physicalPath = Path.Combine(webRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            Assert.That(relativePath, Does.StartWith("/uploads/projects/3/thumbnails/"));
            Assert.That(relativePath, Does.EndWith(".png"));
            Assert.That(File.ReadAllBytes(physicalPath), Is.EqualTo(bytes));
        }

        [TestCase("", "folder", "file name")]
        [TestCase("file.obj", "", "subfolder")]
        [TestCase("filename", "folder", "file extension")]
        public void SaveAsync_Stream_RejectsInvalidFileNameOrSubfolder(string fileName, string subFolder, string scenario)
        {
            using MemoryStream stream = new(new byte[] { 1 });

            Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(stream, fileName, subFolder), scenario);
        }

        [Test]
        public void SaveAsync_Stream_RejectsUnreadableStream()
        {
            using MemoryStream stream = new(new byte[] { 1 });
            stream.Dispose();

            Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(stream, "file.obj", "assets/1"));
        }
    }
}
