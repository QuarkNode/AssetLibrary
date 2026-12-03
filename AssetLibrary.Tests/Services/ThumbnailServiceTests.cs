using AssetLibrary.Data.Models;
using AssetLibrary.Data.Repositories.Contracts;
using AssetLibrary.Services.Contracts;
using AssetLibrary.Services.Models;
using AssetLibrary.Services.Services;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class ThumbnailServiceTests
    {
        private Mock<IFileStorageService> fileStorageServiceMock = null!;
        private Mock<IThumbnailRendererService> thumbnailRendererMock = null!;
        private Mock<IProjectRepository> projectRepositoryMock = null!;
        private Mock<IRevisionRepository> revisionRepositoryMock = null!;
        private ThumbnailService service = null!;

        [SetUp]
        public void SetUp()
        {
            fileStorageServiceMock = new Mock<IFileStorageService>();
            thumbnailRendererMock = new Mock<IThumbnailRendererService>();
            projectRepositoryMock = new Mock<IProjectRepository>();
            revisionRepositoryMock = new Mock<IRevisionRepository>();
            service = new ThumbnailService(
                fileStorageServiceMock.Object,
                thumbnailRendererMock.Object,
                projectRepositoryMock.Object,
                revisionRepositoryMock.Object);
        }

        [Test]
        public async Task GenerateAssetThumbnailAsync_DelegatesToRenderer()
        {
            byte[] expected = { 1, 2, 3 };
            thumbnailRendererMock.Setup(renderer => renderer.RenderAssetAsync("renderer", "model"))
                .ReturnsAsync(expected);

            byte[] result = await service.GenerateAssetThumbnailAsync("renderer", "model");

            Assert.That(result, Is.SameAs(expected));
            thumbnailRendererMock.Verify(renderer => renderer.RenderAssetAsync("renderer", "model"), Times.Once);
        }

        [Test]
        public async Task GenerateProjectThumbnailAsync_DelegatesToRenderer()
        {
            byte[] expected = { 4, 5, 6 };
            IReadOnlyCollection<string> urls = new[] { "model-1", "model-2" };
            thumbnailRendererMock.Setup(renderer => renderer.RenderProjectAsync("renderer", urls))
                .ReturnsAsync(expected);

            byte[] result = await service.GenerateProjectThumbnailAsync("renderer", urls);

            Assert.That(result, Is.SameAs(expected));
            thumbnailRendererMock.Verify(renderer => renderer.RenderProjectAsync("renderer", urls), Times.Once);
        }

        [Test]
        public void SaveAssetThumbnailAsync_ThrowsWhenRevisionIsMissing()
        {
            revisionRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(7)).ReturnsAsync((Revision?)null);

            Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveAssetThumbnailAsync(7, CreateThumbnail()));
            fileStorageServiceMock.Verify(storage => storage.IsValidThumbnailAsync(It.IsAny<ThumbnailUpload?>()), Times.Never);
        }

        [Test]
        public void SaveAssetThumbnailAsync_RejectsInvalidThumbnailBeforeSaving()
        {
            revisionRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(7))
                .ReturnsAsync(new Revision { RevisionId = 7, AssetId = 3 });
            fileStorageServiceMock.Setup(storage => storage.IsValidThumbnailAsync(It.IsAny<ThumbnailUpload?>())).ReturnsAsync(false);

            Assert.ThrowsAsync<InvalidDataException>(() => service.SaveAssetThumbnailAsync(7, CreateThumbnail()));

            fileStorageServiceMock.Verify(storage => storage.SaveAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            revisionRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task SaveAssetThumbnailAsync_SavesAndUpdatesRevisionThenDeletesOldThumbnail()
        {
            Revision revision = new() { RevisionId = 7, AssetId = 3, ThumbnailPath = "old/thumb.png" };
            ThumbnailUpload thumbnail = CreateThumbnail();
            thumbnail.Content.Position = 3;
            revisionRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(7)).ReturnsAsync(revision);
            fileStorageServiceMock.Setup(storage => storage.IsValidThumbnailAsync(thumbnail)).ReturnsAsync(true);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(thumbnail.Content, thumbnail.FileName, "assets/3/thumbnails"))
                .ReturnsAsync("new/thumb.png");
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("old/thumb.png")).Returns(true);

            DateTime startedAt = DateTime.UtcNow;
            string result = await service.SaveAssetThumbnailAsync(7, thumbnail);
            DateTime finishedAt = DateTime.UtcNow;

            Assert.That(result, Is.EqualTo("new/thumb.png"));
            Assert.That(thumbnail.Content.Position, Is.Zero);
            Assert.That(revision.ThumbnailPath, Is.EqualTo("new/thumb.png"));
            Assert.That(revision.ThumbnailGeneratedOn, Is.Not.Null);
            Assert.That(revision.ThumbnailGeneratedOn!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            Assert.That(revision.ThumbnailGeneratedOn.Value, Is.InRange(startedAt, finishedAt));
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/thumb.png"), Times.Once);
        }

        [Test]
        public void SaveAssetThumbnailAsync_CleansNewFileAndRethrowsWhenPersistenceFails()
        {
            Revision revision = new() { RevisionId = 7, AssetId = 3, ThumbnailPath = "old/thumb.png" };
            ThumbnailUpload thumbnail = CreateThumbnail();
            InvalidOperationException failure = new("save failed");
            revisionRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(7)).ReturnsAsync(revision);
            fileStorageServiceMock.Setup(storage => storage.IsValidThumbnailAsync(thumbnail)).ReturnsAsync(true);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(thumbnail.Content, thumbnail.FileName, "assets/3/thumbnails"))
                .ReturnsAsync("new/thumb.png");
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ThrowsAsync(failure);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("new/thumb.png")).Returns(true);

            InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(
                () => service.SaveAssetThumbnailAsync(7, thumbnail));

            Assert.That(thrown, Is.SameAs(failure));
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("new/thumb.png"), Times.Once);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/thumb.png"), Times.Never);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("same.png")]
        public async Task SaveAssetThumbnailAsync_DoesNotDeleteBlankOrUnchangedOldPath(string? oldPath)
        {
            Revision revision = new() { RevisionId = 7, AssetId = 3, ThumbnailPath = oldPath };
            ThumbnailUpload thumbnail = CreateThumbnail();
            revisionRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(7)).ReturnsAsync(revision);
            fileStorageServiceMock.Setup(storage => storage.IsValidThumbnailAsync(thumbnail)).ReturnsAsync(true);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(thumbnail.Content, thumbnail.FileName, "assets/3/thumbnails"))
                .ReturnsAsync("same.png");
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            await service.SaveAssetThumbnailAsync(7, thumbnail);

            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public void SaveProjectThumbnailAsync_ThrowsWhenProjectIsMissing()
        {
            projectRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(5)).ReturnsAsync((Project?)null);

            Assert.ThrowsAsync<InvalidOperationException>(() => service.SaveProjectThumbnailAsync(5, CreateThumbnail()));
            fileStorageServiceMock.Verify(storage => storage.IsValidThumbnailAsync(It.IsAny<ThumbnailUpload?>()), Times.Never);
        }

        [Test]
        public async Task SaveProjectThumbnailAsync_ValidatesAndPersistsUnderProjectThumbnailFolder()
        {
            Project project = new() { ProjectId = 5, ThumbnailPath = "old/project.png" };
            ThumbnailUpload thumbnail = CreateThumbnail();
            projectRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(5)).ReturnsAsync(project);
            fileStorageServiceMock.Setup(storage => storage.IsValidThumbnailAsync(thumbnail)).ReturnsAsync(true);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(thumbnail.Content, thumbnail.FileName, "projects/5/thumbnails"))
                .ReturnsAsync("new/project.png");
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("old/project.png")).Returns(true);

            string result = await service.SaveProjectThumbnailAsync(5, thumbnail);

            Assert.That(result, Is.EqualTo("new/project.png"));
            Assert.That(thumbnail.Content.Position, Is.Zero);
            Assert.That(project.ThumbnailPath, Is.EqualTo("new/project.png"));
            Assert.That(project.ThumbnailGeneratedOn!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/project.png"), Times.Once);
        }

        [Test]
        public void SaveProjectThumbnailAsync_CleansNewFileAndRethrowsWhenPersistenceFails()
        {
            Project project = new() { ProjectId = 5, ThumbnailPath = "old/project.png" };
            ThumbnailUpload thumbnail = CreateThumbnail();
            IOException failure = new("save failed");
            projectRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(5)).ReturnsAsync(project);
            fileStorageServiceMock.Setup(storage => storage.IsValidThumbnailAsync(thumbnail)).ReturnsAsync(true);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(thumbnail.Content, thumbnail.FileName, "projects/5/thumbnails"))
                .ReturnsAsync("new/project.png");
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ThrowsAsync(failure);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("new/project.png")).Returns(true);

            IOException? thrown = Assert.ThrowsAsync<IOException>(() => service.SaveProjectThumbnailAsync(5, thumbnail));

            Assert.That(thrown, Is.SameAs(failure));
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("new/project.png"), Times.Once);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/project.png"), Times.Never);
        }

        [Test]
        public void ClearProjectThumbnailAsync_ThrowsWhenProjectIsMissing()
        {
            projectRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(5)).ReturnsAsync((Project?)null);

            Assert.ThrowsAsync<InvalidOperationException>(() => service.ClearProjectThumbnailAsync(5));
        }

        [Test]
        public async Task ClearProjectThumbnailAsync_ClearsMetadataSavesAndDeletesOldFile()
        {
            Project project = new()
            {
                ProjectId = 5,
                ThumbnailPath = "old/project.png",
                ThumbnailGeneratedOn = DateTime.UtcNow
            };
            projectRepositoryMock.Setup(repository => repository.GetForThumbnailUpdateAsync(5)).ReturnsAsync(project);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("old/project.png")).Returns(true);

            await service.ClearProjectThumbnailAsync(5);

            Assert.That(project.ThumbnailPath, Is.Null);
            Assert.That(project.ThumbnailGeneratedOn, Is.Null);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/project.png"), Times.Once);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void DeleteThumbnail_ReturnsTrueWithoutCallingStorageForBlankPaths(string? path)
        {
            Assert.That(service.DeleteThumbnail(path), Is.True);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public void DeleteThumbnail_ReturnsFileStorageResultForPath()
        {
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("thumb.png")).Returns(false);

            Assert.That(service.DeleteThumbnail("thumb.png"), Is.False);
        }

        private static ThumbnailUpload CreateThumbnail() => new()
        {
            Content = new MemoryStream(new byte[] { 1, 2, 3, 4 }),
            FileName = "thumbnail.png",
            Length = 4
        };
    }
}
