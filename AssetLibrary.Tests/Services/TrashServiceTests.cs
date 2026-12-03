using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Data.Repositories.Contracts;
using AssetLibrary.Services.Contracts;
using AssetLibrary.Services.Models.Asset;
using AssetLibrary.Services.Models.Revision;
using AssetLibrary.Services.Models.Trash;
using AssetLibrary.Services.Services;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class TrashServiceTests
    {
        private Mock<IFileStorageService> fileStorageServiceMock = null!;
        private Mock<IProjectRepository> projectRepositoryMock = null!;
        private Mock<IAssetRepository> assetRepositoryMock = null!;
        private Mock<IRevisionRepository> revisionRepositoryMock = null!;
        private Mock<IThumbnailService> thumbnailServiceMock = null!;
        private TrashService service = null!;

        [SetUp]
        public void SetUp()
        {
            fileStorageServiceMock = new Mock<IFileStorageService>();
            projectRepositoryMock = new Mock<IProjectRepository>();
            assetRepositoryMock = new Mock<IAssetRepository>();
            revisionRepositoryMock = new Mock<IRevisionRepository>();
            thumbnailServiceMock = new Mock<IThumbnailService>();
            service = new TrashService(
                fileStorageServiceMock.Object,
                projectRepositoryMock.Object,
                assetRepositoryMock.Object,
                revisionRepositoryMock.Object,
                thumbnailServiceMock.Object);
        }

        [Test]
        public async Task GetDeletedProjectDetailsAsync_ReturnsNullWhenProjectIsMissing()
        {
            projectRepositoryMock
                .Setup(repository => repository.GetDeletedProjectDetailsByIdAsNoTrackingAsync(4, 9))
                .ReturnsAsync((Project?)null);

            Assert.That(await service.GetDeletedProjectDetailsAsync(4, 9), Is.Null);
        }

        [Test]
        public async Task GetDeletedProjectDetailsAsync_MapsProjectAndAssetCards()
        {
            Project project = CreateProject(4);
            project.ProjectName = "Deleted project";
            project.Description = "Description";
            project.Owner = new User { FirstName = "Ada", LastName = "Lovelace" };
            project.Status = Status.Released;
            project.CreatedOn = DateTime.UtcNow.AddDays(-10);
            project.DeletedOn = DateTime.UtcNow.AddDays(-1);
            project.ThumbnailPath = "projects/4/thumb.png";
            Asset asset = CreateAsset(8);
            asset.AssetName = "Part";
            asset.PartNumber = "PN-8";
            asset.Material = new Material { MaterialId = 3, MaterialName = "Steel" };
            asset.CurrentRevision = new Revision { RevisionNumber = 5, ThumbnailPath = "assets/8/thumb.png" };
            asset.Revisions = new List<Revision> { new(), new() };
            Asset noRevisionAsset = CreateAsset(9);
            noRevisionAsset.CurrentRevision = null;
            noRevisionAsset.Revisions = null!;
            project.Assets = new List<Asset> { asset, noRevisionAsset };
            projectRepositoryMock
                .Setup(repository => repository.GetDeletedProjectDetailsByIdAsNoTrackingAsync(4, 9))
                .ReturnsAsync(project);

            DeletedProjectDetailsViewModel? result = await service.GetDeletedProjectDetailsAsync(4, 9);

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result!.ProjectId, Is.EqualTo(4));
                Assert.That(result.ProjectName, Is.EqualTo("Deleted project"));
                Assert.That(result.Description, Is.EqualTo("Description"));
                Assert.That(result.OwnerFirstName, Is.EqualTo("Ada"));
                Assert.That(result.OwnerLastName, Is.EqualTo("Lovelace"));
                Assert.That(result.Status, Is.EqualTo(Status.Released));
                Assert.That(result.CreatedOn, Is.EqualTo(project.CreatedOn));
                Assert.That(result.DeletedOn, Is.EqualTo(project.DeletedOn));
                Assert.That(result.ThumbnailPath, Is.EqualTo(project.ThumbnailPath));
                Assert.That(result.Assets, Has.Count.EqualTo(2));
                Assert.That(result.Assets[0].ProjectId, Is.EqualTo(4));
                Assert.That(result.Assets[0].AssetId, Is.EqualTo(8));
                Assert.That(result.Assets[0].AssetName, Is.EqualTo("Part"));
                Assert.That(result.Assets[0].PartNumber, Is.EqualTo("PN-8"));
                Assert.That(result.Assets[0].Status, Is.EqualTo(asset.Status));
                Assert.That(result.Assets[0].IsDeleted, Is.True);
                Assert.That(result.Assets[0].RevisionCount, Is.EqualTo(2));
                Assert.That(result.Assets[0].CurrentRevisionNumber, Is.EqualTo(5));
                Assert.That(result.Assets[0].MaterialName, Is.EqualTo("Steel"));
                Assert.That(result.Assets[0].ThumbnailPath, Is.EqualTo("assets/8/thumb.png"));
                Assert.That(result.Assets[1].RevisionCount, Is.Zero);
                Assert.That(result.Assets[1].CurrentRevisionNumber, Is.Null);
                Assert.That(result.Assets[1].MaterialName, Is.Null);
                Assert.That(result.Assets[1].ThumbnailPath, Is.Null);
            });
        }

        [Test]
        public async Task GetDeletedProjectsViewModelAsync_MapsProjectsInRepositoryOrder()
        {
            projectRepositoryMock
                .Setup(repository => repository.GetSoftDeletedProjectsByUserIdAsNoTrackingAsync(9))
                .ReturnsAsync(new List<Project>
                {
                    CreateProject(4, "First", "first.png", CreateAsset(1), CreateAsset(2)),
                    CreateProject(5, "Second", null)
                });

            List<DeletedProjectViewModel> result = await service.GetDeletedProjectsViewModelAsync(9);

            Assert.That(result.Select(project =>
                (project.ProjectId, project.ProjectName, project.ThumbnailUrl, project.AssetCount)), Is.EqualTo(new[]
            {
                (4, "First", "first.png", 2),
                (5, "Second", (string?)null, 0)
            }));
        }

        [Test]
        public async Task GetDeletedAssetCurrentRevisionFileAsync_ReturnsNullWhenRevisionIsMissing()
        {
            revisionRepositoryMock
                .Setup(repository => repository.GetCurrentRevisionForDeletedAssetAsync(8, 9))
                .ReturnsAsync((Revision?)null);

            Assert.That(await service.GetDeletedAssetCurrentRevisionFileAsync(8, 9), Is.Null);
        }

        [Test]
        public async Task GetDeletedAssetCurrentRevisionFileAsync_MapsFileAndNormalizesNullThumbnail()
        {
            Revision revision = CreateRevision(11, 8);
            revision.ThumbnailPath = null;
            revisionRepositoryMock
                .Setup(repository => repository.GetCurrentRevisionForDeletedAssetAsync(8, 9))
                .ReturnsAsync(revision);

            RevisionFileViewModel? result = await service.GetDeletedAssetCurrentRevisionFileAsync(8, 9);

            Assert.Multiple(() =>
            {
                Assert.That(result!.RevisionId, Is.EqualTo(11));
                Assert.That(result.AssetId, Is.EqualTo(8));
                Assert.That(result.FilePath, Is.EqualTo("assets/8/rev.obj"));
                Assert.That(result.ThumbnailPath, Is.Empty);
                Assert.That(result.OriginalFileName, Is.EqualTo("rev.obj"));
                Assert.That(result.FileExtension, Is.EqualTo(".obj"));
            });
        }

        [Test]
        public async Task GetDeletedRevisionFileAsync_ReturnsNullWhenRevisionIsMissing()
        {
            revisionRepositoryMock
                .Setup(repository => repository.GetForDeletedAssetByUserAsync(11, 9))
                .ReturnsAsync((Revision?)null);

            Assert.That(await service.GetDeletedRevisionFileAsync(11, 9), Is.Null);
        }

        [Test]
        public async Task GetDeletedRevisionFileAsync_MapsRevisionFields()
        {
            Revision revision = CreateRevision(11, 8);
            revision.ThumbnailPath = "thumbs/rev.png";
            revisionRepositoryMock
                .Setup(repository => repository.GetForDeletedAssetByUserAsync(11, 9))
                .ReturnsAsync(revision);

            RevisionFileViewModel? result = await service.GetDeletedRevisionFileAsync(11, 9);

            Assert.Multiple(() =>
            {
                Assert.That(result!.RevisionId, Is.EqualTo(11));
                Assert.That(result.AssetId, Is.EqualTo(8));
                Assert.That(result.FilePath, Is.EqualTo("assets/8/rev.obj"));
                Assert.That(result.ThumbnailPath, Is.EqualTo("thumbs/rev.png"));
                Assert.That(result.OriginalFileName, Is.EqualTo("rev.obj"));
                Assert.That(result.FileExtension, Is.EqualTo(".obj"));
            });
        }

        [Test]
        public async Task RestoreProjectAsync_ReturnsFalseWithoutSavingWhenProjectIsMissing()
        {
            projectRepositoryMock.Setup(repository => repository.GetDeletedByIdAndUserAsync(4, 9)).ReturnsAsync((Project?)null);

            Assert.That(await service.RestoreProjectAsync(4, 9), Is.False);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task RestoreProjectAsync_RestoresProjectAndEveryAsset()
        {
            Project project = CreateProject(4);
            project.IsDeleted = true;
            project.DeletedOn = DateTime.UtcNow.AddDays(-1);
            Asset deletedAsset = CreateAsset(8);
            deletedAsset.IsDeleted = true;
            deletedAsset.DeletedOn = project.DeletedOn;
            Asset activeAsset = CreateAsset(9);
            project.Assets = new List<Asset> { deletedAsset, activeAsset };
            projectRepositoryMock.Setup(repository => repository.GetDeletedByIdAndUserAsync(4, 9)).ReturnsAsync(project);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            bool result = await service.RestoreProjectAsync(4, 9);

            Assert.That(result, Is.True);
            Assert.That(project.IsDeleted, Is.False);
            Assert.That(project.DeletedOn, Is.Null);
            Assert.That(project.Assets.All(asset => !asset.IsDeleted && asset.DeletedOn == null), Is.True);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task DeletePermanentlyAsync_ProjectReturnsFalseWhenNotFound()
        {
            projectRepositoryMock
                .Setup(repository => repository.GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(4, 9))
                .ReturnsAsync((Project?)null);

            Assert.That(await service.DeletePermanentlyAsync(4, 9), Is.False);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Never);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeletePermanentlyAsync_ProjectAttemptsEveryDeleteAndDoesNotMutateWhenOneFails()
        {
            Project project = CreateDeletedProjectWithRevisions();
            projectRepositoryMock
                .Setup(repository => repository.GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(4, 9))
                .ReturnsAsync(project);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile(It.IsAny<string>())).Returns<string>(path => path != "assets/8/a.obj");
            thumbnailServiceMock.Setup(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>())).Returns(true);

            bool result = await service.DeletePermanentlyAsync(4, 9);

            Assert.That(result, Is.False);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Exactly(2));
            thumbnailServiceMock.Verify(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>()), Times.Exactly(3));
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
            projectRepositoryMock.Verify(repository => repository.Remove(It.IsAny<Project>()), Times.Never);
        }

        [Test]
        public async Task DeletePermanentlyAsync_ProjectDeletesFilesThenRemovesAllEntities()
        {
            Project project = CreateDeletedProjectWithRevisions();
            List<string> calls = new();
            projectRepositoryMock
                .Setup(repository => repository.GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(4, 9))
                .ReturnsAsync(project);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile(It.IsAny<string>()))
                .Callback<string>(_ => calls.Add("file"))
                .Returns(true);
            thumbnailServiceMock.Setup(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>()))
                .Callback<string?>(_ => calls.Add("thumbnail"))
                .Returns(true);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync())
                .Callback(() => calls.Add("save"))
                .ReturnsAsync(1);
            revisionRepositoryMock.Setup(repository => repository.RemoveRange(It.IsAny<IEnumerable<Revision>>()))
                .Callback<IEnumerable<Revision>>(_ => calls.Add("remove-revisions"));
            assetRepositoryMock.Setup(repository => repository.RemoveRange(It.IsAny<IEnumerable<Asset>>()))
                .Callback<IEnumerable<Asset>>(_ => calls.Add("remove-assets"));
            projectRepositoryMock.Setup(repository => repository.Remove(project)).Callback(() => calls.Add("remove-project"));

            bool result = await service.DeletePermanentlyAsync(4, 9);

            Assert.That(result, Is.True);
            Assert.That(project.Assets.All(asset => asset.CurrentRevisionId == null), Is.True);
            Assert.That(calls.TakeLast(5), Is.EqualTo(new[]
            {
                "save", "remove-revisions", "remove-assets", "remove-project", "save"
            }));
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Exactly(2));
        }

        [Test]
        public async Task DeleteAssetPermanentlyAsync_ReturnsFalseWhenAssetIsMissing()
        {
            assetRepositoryMock.Setup(repository => repository.GetDeletedWithRevisionsForUserAsync(8, 9)).ReturnsAsync((Asset?)null);

            Assert.That(await service.DeleteAssetPermanentlyAsync(8, 9), Is.False);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Never);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteAssetPermanentlyAsync_AttemptsAllPathsAndSkipsDatabaseChangesOnFailure()
        {
            Asset asset = CreateAsset(8);
            asset.CurrentRevisionId = 12;
            asset.Revisions = new List<Revision>
            {
                CreateRevision(11, 8, "one.obj", null),
                CreateRevision(12, 8, "two.obj", "thumb.png")
            };
            assetRepositoryMock.Setup(repository => repository.GetDeletedWithRevisionsForUserAsync(8, 9)).ReturnsAsync(asset);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile(It.IsAny<string>())).Returns(true);
            thumbnailServiceMock.Setup(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>())).Returns<string?>(path => path != "thumb.png");

            bool result = await service.DeleteAssetPermanentlyAsync(8, 9);

            Assert.That(result, Is.False);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Exactly(2));
            thumbnailServiceMock.Verify(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>()), Times.Exactly(2));
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
            assetRepositoryMock.Verify(repository => repository.Remove(It.IsAny<Asset>()), Times.Never);
        }

        [Test]
        public async Task DeleteAssetPermanentlyAsync_ClearsRevisionAndRemovesAssetWhenCleanupSucceeds()
        {
            Asset asset = CreateAsset(8);
            asset.CurrentRevisionId = 12;
            List<Revision> revisions = new() { CreateRevision(11, 8, "one.obj", null) };
            asset.Revisions = revisions;
            List<string> calls = new();
            assetRepositoryMock.Setup(repository => repository.GetDeletedWithRevisionsForUserAsync(8, 9)).ReturnsAsync(asset);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile(It.IsAny<string>())).Returns(true);
            thumbnailServiceMock.Setup(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>())).Returns(true);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).Callback(() => calls.Add("save")).ReturnsAsync(1);
            revisionRepositoryMock.Setup(repository => repository.RemoveRange(It.IsAny<IEnumerable<Revision>>()))
                .Callback<IEnumerable<Revision>>(_ => calls.Add("remove-revisions"));
            assetRepositoryMock.Setup(repository => repository.Remove(asset)).Callback(() => calls.Add("remove-asset"));

            bool result = await service.DeleteAssetPermanentlyAsync(8, 9);

            Assert.That(result, Is.True);
            Assert.That(asset.CurrentRevisionId, Is.Null);
            Assert.That(calls, Is.EqualTo(new[] { "save", "remove-revisions", "remove-asset", "save" }));
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Exactly(2));
        }

        private static Project CreateProject(int id, string name = "Project", string? thumbnailPath = null, params Asset[] assets) => new()
        {
            ProjectId = id,
            OwnerId = 9,
            ProjectName = name,
            ThumbnailPath = thumbnailPath,
            CreatedOn = DateTime.UtcNow,
            Status = Status.Draft,
            Owner = new User { FirstName = "Owner", LastName = "Name" },
            Assets = assets.ToList()
        };

        private static Asset CreateAsset(int id) => new()
        {
            AssetId = id,
            ProjectId = 4,
            AssetName = $"Asset {id}",
            Status = Status.Draft,
            Revisions = new List<Revision>()
        };

        private static Revision CreateRevision(int id, int assetId, string filePath = "assets/8/rev.obj", string? thumbnailPath = "thumb.png") => new()
        {
            RevisionId = id,
            AssetId = assetId,
            FilePath = filePath,
            ThumbnailPath = thumbnailPath,
            OriginalFileName = "rev.obj",
            FileExtension = ".obj",
            RevisionNumber = id,
            FileSizeBytes = 100,
            UploadedOn = DateTime.UtcNow
        };

        private static Project CreateDeletedProjectWithRevisions()
        {
            Project project = CreateProject(4, "Deleted", "project.png");
            Asset first = CreateAsset(8);
            first.CurrentRevisionId = 11;
            first.Revisions = new List<Revision>
            {
                CreateRevision(11, 8, "assets/8/a.obj", "assets/8/a.png")
            };
            Asset second = CreateAsset(9);
            second.CurrentRevisionId = 12;
            second.Revisions = new List<Revision>
            {
                CreateRevision(12, 9, "assets/9/b.obj", "assets/9/b.png")
            };
            project.Assets = new List<Asset> { first, second };
            return project;
        }
    }
}
