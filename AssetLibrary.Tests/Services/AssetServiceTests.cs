using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Data.Repositories.Contracts;
using AssetLibrary.Services.Contracts;
using AssetLibrary.Services.Models;
using AssetLibrary.Services.Models.Asset;
using AssetLibrary.Services.Models.Revision;
using AssetLibrary.Services.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class AssetServiceTests
    {
        private Mock<IFileStorageService> fileStorageServiceMock = null!;
        private Mock<IThumbnailService> thumbnailServiceMock = null!;
        private Mock<IProjectRepository> projectRepositoryMock = null!;
        private Mock<IAssetRepository> assetRepositoryMock = null!;
        private Mock<IRevisionRepository> revisionRepositoryMock = null!;
        private Mock<IMaterialRepository> materialRepositoryMock = null!;
        private Mock<ILogger<AssetService>> loggerMock = null!;
        private AssetService service = null!;

        [SetUp]
        public void SetUp()
        {
            fileStorageServiceMock = new Mock<IFileStorageService>();
            thumbnailServiceMock = new Mock<IThumbnailService>();
            projectRepositoryMock = new Mock<IProjectRepository>();
            assetRepositoryMock = new Mock<IAssetRepository>();
            revisionRepositoryMock = new Mock<IRevisionRepository>();
            materialRepositoryMock = new Mock<IMaterialRepository>();
            loggerMock = new Mock<ILogger<AssetService>>();

            service = new AssetService(
                fileStorageServiceMock.Object,
                thumbnailServiceMock.Object,
                projectRepositoryMock.Object,
                assetRepositoryMock.Object,
                revisionRepositoryMock.Object,
                materialRepositoryMock.Object,
                loggerMock.Object);
        }

        [Test]
        public async Task GetAssetDetailsAsync_ReturnsNullWhenAssetIsMissing()
        {
            assetRepositoryMock
                .Setup(repository => repository.GetDetailsForUserAsNoTrackingAsync(4, 9))
                .ReturnsAsync((Asset?)null);

            AssetDetailsViewModel? result = await service.GetAssetDetailsAsync(4, 9);

            Assert.That(result, Is.Null);
            assetRepositoryMock.Verify(repository => repository.GetDetailsForUserAsNoTrackingAsync(4, 9), Times.Once);
        }

        [Test]
        public async Task GetAssetDetailsAsync_MapsAssetAndSortedRevisionData()
        {
            Asset asset = CreateAsset(4, 9);
            asset.AssetName = "Bracket";
            asset.PartNumber = "PN-4";
            asset.Description = "Description";
            asset.Status = Status.Released;
            asset.CreatedOn = DateTime.UtcNow.AddDays(-2);
            asset.CurrentRevisionId = 21;
            asset.Project = CreateProject(6, 9, "Project 6");
            asset.Material = new Material { MaterialId = 3, MaterialName = "Steel" };
            asset.Owner = new User { FirstName = "Ada", LastName = "Lovelace" };
            asset.CurrentRevision = new Revision { RevisionNumber = 3 };
            asset.Revisions = new List<Revision>
            {
                CreateRevision(11, 1, "First notes", new User { FirstName = "Grace", LastName = "Hopper" }),
                CreateRevision(13, 3, "Third notes", new User { FirstName = "Katherine", LastName = "Johnson" }),
                CreateRevision(12, 2, "Second notes", null)
            };
            assetRepositoryMock
                .Setup(repository => repository.GetDetailsForUserAsNoTrackingAsync(4, 9))
                .ReturnsAsync(asset);

            AssetDetailsViewModel? result = await service.GetAssetDetailsAsync(4, 9);

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result!.AssetId, Is.EqualTo(4));
                Assert.That(result.AssetName, Is.EqualTo("Bracket"));
                Assert.That(result.PartNumber, Is.EqualTo("PN-4"));
                Assert.That(result.Description, Is.EqualTo("Description"));
                Assert.That(result.Status, Is.EqualTo(Status.Released));
                Assert.That(result.CreatedOn, Is.EqualTo(asset.CreatedOn));
                Assert.That(result.CurrentRevisionId, Is.EqualTo(21));
                Assert.That(result.ProjectId, Is.EqualTo(6));
                Assert.That(result.ProjectName, Is.EqualTo("Project 6"));
                Assert.That(result.MaterialName, Is.EqualTo("Steel"));
                Assert.That(result.OwnerName, Is.EqualTo("Ada Lovelace"));
                Assert.That(result.CurrentRevisionNumber, Is.EqualTo(3));
                Assert.That(result.Revisions.Select(revision => revision.RevisionNumber), Is.EqualTo(new[] { 3, 2, 1 }));
                Assert.That(result.Revisions[0].RevisionId, Is.EqualTo(13));
                Assert.That(result.Revisions[0].UploadedOn, Is.EqualTo(asset.Revisions.Single(revision => revision.RevisionId == 13).UploadedOn));
                Assert.That(result.Revisions[0].FileSizeBytes, Is.EqualTo(130));
                Assert.That(result.Revisions[0].ChangeNotes, Is.EqualTo("Third notes"));
                Assert.That(result.Revisions[0].UploadedByOwnerName, Is.EqualTo("Katherine Johnson"));
                Assert.That(result.Revisions[1].UploadedByOwnerName, Is.Null);
            });
        }

        [Test]
        public async Task GetAssetDetailsAsync_MapsOptionalNavigationValuesToNull()
        {
            Asset asset = CreateAsset(4, 9);
            asset.Project = null!;
            asset.Material = null;
            asset.Owner = null!;
            asset.CurrentRevision = null;
            asset.Revisions = new List<Revision>
            {
                CreateRevision(11, 1, "Notes", null)
            };
            assetRepositoryMock
                .Setup(repository => repository.GetDetailsForUserAsNoTrackingAsync(4, 9))
                .ReturnsAsync(asset);

            AssetDetailsViewModel? result = await service.GetAssetDetailsAsync(4, 9);

            Assert.Multiple(() =>
            {
                Assert.That(result!.ProjectId, Is.Null);
                Assert.That(result.ProjectName, Is.Null);
                Assert.That(result.MaterialName, Is.Null);
                Assert.That(result.OwnerName, Is.Null);
                Assert.That(result.CurrentRevisionNumber, Is.Null);
                Assert.That(result.Revisions.Single().UploadedByOwnerName, Is.Null);
            });
        }

        [Test]
        public async Task GetDeleteAssetViewModelAsync_ReturnsNullWhenAssetIsMissing()
        {
            assetRepositoryMock.Setup(repository => repository.GetForDeleteViewModelAsync(4, 9)).ReturnsAsync((Asset?)null);

            Assert.That(await service.GetDeleteAssetViewModelAsync(4, 9), Is.Null);
        }

        [Test]
        public async Task GetDeleteAssetViewModelAsync_MapsAssetProjectAndThumbnail()
        {
            Asset asset = CreateAsset(4, 9);
            asset.AssetName = "Bracket";
            asset.Project = CreateProject(6, 9, "Project 6");
            asset.CurrentRevision = new Revision { ThumbnailPath = "thumbs/4.png" };
            assetRepositoryMock.Setup(repository => repository.GetForDeleteViewModelAsync(4, 9)).ReturnsAsync(asset);

            DeleteAssetViewModel? result = await service.GetDeleteAssetViewModelAsync(4, 9);

            Assert.Multiple(() =>
            {
                Assert.That(result!.AssetId, Is.EqualTo(4));
                Assert.That(result.AssetName, Is.EqualTo("Bracket"));
                Assert.That(result.ProjectId, Is.EqualTo(6));
                Assert.That(result.ProjectName, Is.EqualTo("Project 6"));
                Assert.That(result.ThumbnailPath, Is.EqualTo("thumbs/4.png"));
            });
        }

        [Test]
        public async Task GetDeleteAssetViewModelAsync_MapsNullThumbnailWhenCurrentRevisionIsMissing()
        {
            Asset asset = CreateAsset(4, 9);
            asset.Project = CreateProject(6, 9, "Project 6");
            asset.CurrentRevision = null;
            assetRepositoryMock.Setup(repository => repository.GetForDeleteViewModelAsync(4, 9)).ReturnsAsync(asset);

            DeleteAssetViewModel? result = await service.GetDeleteAssetViewModelAsync(4, 9);

            Assert.That(result!.ThumbnailPath, Is.Null);
        }

        [Test]
        public async Task GetRevisionFileAsync_ReturnsNullWhenRevisionIsMissing()
        {
            revisionRepositoryMock.Setup(repository => repository.GetForUserWithAssetAsync(12, 9)).ReturnsAsync((Revision?)null);

            Assert.That(await service.GetRevisionFileAsync(12, 9), Is.Null);
        }

        [Test]
        public async Task GetRevisionFileAsync_MapsRevisionAndUsesEmptyThumbnailForNull()
        {
            Revision revision = CreateRevision(12, 2, "Notes", null);
            revision.Asset = CreateAsset(4, 9);
            revision.FilePath = "assets/4/file.obj";
            revision.OriginalFileName = "file.obj";
            revision.FileExtension = ".obj";
            revision.ThumbnailPath = null;
            revisionRepositoryMock.Setup(repository => repository.GetForUserWithAssetAsync(12, 9)).ReturnsAsync(revision);

            RevisionFileViewModel? result = await service.GetRevisionFileAsync(12, 9);

            Assert.Multiple(() =>
            {
                Assert.That(result!.RevisionId, Is.EqualTo(12));
                Assert.That(result.AssetId, Is.EqualTo(4));
                Assert.That(result.FilePath, Is.EqualTo("assets/4/file.obj"));
                Assert.That(result.ThumbnailPath, Is.Empty);
                Assert.That(result.OriginalFileName, Is.EqualTo("file.obj"));
                Assert.That(result.FileExtension, Is.EqualTo(".obj"));
            });
        }

        [Test]
        public async Task GetCurrentRevisionFileAsync_ReturnsNullWhenRevisionIsMissing()
        {
            revisionRepositoryMock
                .Setup(repository => repository.GetCurrentForAssetUserAsNoTrackingAsync(4, 9))
                .ReturnsAsync((Revision?)null);

            Assert.That(await service.GetCurrentRevisionFileAsync(4, 9), Is.Null);
        }

        [Test]
        public async Task GetCurrentRevisionFileAsync_MapsRevisionAndNormalizesNullThumbnail()
        {
            Revision revision = CreateRevision(12, 2, "Notes", null);
            revision.AssetId = 4;
            revision.FilePath = "assets/4/file.obj";
            revision.OriginalFileName = "file.obj";
            revision.FileExtension = ".obj";
            revision.ThumbnailPath = null;
            revisionRepositoryMock
                .Setup(repository => repository.GetCurrentForAssetUserAsNoTrackingAsync(4, 9))
                .ReturnsAsync(revision);

            RevisionFileViewModel? result = await service.GetCurrentRevisionFileAsync(4, 9);

            Assert.Multiple(() =>
            {
                Assert.That(result!.RevisionId, Is.EqualTo(12));
                Assert.That(result.AssetId, Is.EqualTo(4));
                Assert.That(result.FilePath, Is.EqualTo("assets/4/file.obj"));
                Assert.That(result.ThumbnailPath, Is.Empty);
                Assert.That(result.OriginalFileName, Is.EqualTo("file.obj"));
                Assert.That(result.FileExtension, Is.EqualTo(".obj"));
            });
        }

        [Test]
        public async Task DeleteRevisionAsync_ReturnsNullWithoutSavingWhenRevisionIsMissing()
        {
            revisionRepositoryMock.Setup(repository => repository.GetForUserWithAssetAsync(12, 9)).ReturnsAsync((Revision?)null);

            Assert.That(await service.DeleteRevisionAsync(12, 9), Is.Null);
            revisionRepositoryMock.Verify(repository => repository.Remove(It.IsAny<Revision>()), Times.Never);
            revisionRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteRevisionAsync_RestoresPreviousRevisionWhenDeletingCurrent()
        {
            Asset asset = CreateAsset(4, 9);
            asset.CurrentRevisionId = 12;
            Revision revision = CreateRevision(12, 3, "Current", null);
            revision.Asset = asset;
            Revision previousRevision = CreateRevision(11, 2, "Previous", null);
            revisionRepositoryMock.Setup(repository => repository.GetForUserWithAssetAsync(12, 9)).ReturnsAsync(revision);
            revisionRepositoryMock.Setup(repository => repository.GetPreviousForAssetAsync(4, 12)).ReturnsAsync(previousRevision);
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            string? returnedPath = await service.DeleteRevisionAsync(12, 9);

            Assert.Multiple(() =>
            {
                Assert.That(returnedPath, Is.EqualTo(revision.FilePath));
                Assert.That(asset.CurrentRevision, Is.SameAs(previousRevision));
                Assert.That(asset.CurrentRevisionId, Is.EqualTo(11));
            });
            revisionRepositoryMock.Verify(repository => repository.Remove(revision), Times.Once);
            revisionRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task DeleteRevisionAsync_ClearsCurrentRevisionWhenNoPreviousRevisionExists()
        {
            Asset asset = CreateAsset(4, 9);
            asset.CurrentRevisionId = 12;
            Revision revision = CreateRevision(12, 1, "Current", null);
            revision.Asset = asset;
            revisionRepositoryMock.Setup(repository => repository.GetForUserWithAssetAsync(12, 9)).ReturnsAsync(revision);
            revisionRepositoryMock.Setup(repository => repository.GetPreviousForAssetAsync(4, 12)).ReturnsAsync((Revision?)null);
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            await service.DeleteRevisionAsync(12, 9);

            Assert.That(asset.CurrentRevisionId, Is.Null);
            Assert.That(asset.CurrentRevision, Is.Null);
        }

        [Test]
        public async Task DeleteRevisionAsync_DoesNotChangeCurrentRevisionWhenDeletingOlderRevision()
        {
            Asset asset = CreateAsset(4, 9);
            Revision currentRevision = CreateRevision(13, 3, "Current", null);
            asset.CurrentRevisionId = currentRevision.RevisionId;
            asset.CurrentRevision = currentRevision;
            Revision olderRevision = CreateRevision(12, 2, "Older", null);
            olderRevision.Asset = asset;
            revisionRepositoryMock.Setup(repository => repository.GetForUserWithAssetAsync(12, 9)).ReturnsAsync(olderRevision);
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            string? result = await service.DeleteRevisionAsync(12, 9);

            Assert.That(result, Is.EqualTo(olderRevision.FilePath));
            Assert.That(asset.CurrentRevision, Is.SameAs(currentRevision));
            Assert.That(asset.CurrentRevisionId, Is.EqualTo(13));
            revisionRepositoryMock.Verify(repository => repository.GetPreviousForAssetAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetAddRevisionViewModelAsync_ReturnsNullWhenAssetIsMissing()
        {
            assetRepositoryMock.Setup(repository => repository.GetForUserAsNoTrackingAsync(4, 9)).ReturnsAsync((Asset?)null);

            Assert.That(await service.GetAddRevisionViewModelAsync(4, 9), Is.Null);
            revisionRepositoryMock.Verify(repository => repository.GetNextRevisionNumberAsync(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task GetAddRevisionViewModelAsync_MapsAssetAndIncrementsRevisionNumber()
        {
            Asset asset = CreateAsset(4, 9);
            asset.ProjectId = 7;
            asset.AssetName = "Bracket";
            assetRepositoryMock.Setup(repository => repository.GetForUserAsNoTrackingAsync(4, 9)).ReturnsAsync(asset);
            revisionRepositoryMock.Setup(repository => repository.GetNextRevisionNumberAsync(4)).ReturnsAsync(3);

            AddRevisionViewModel? result = await service.GetAddRevisionViewModelAsync(4, 9);

            Assert.Multiple(() =>
            {
                Assert.That(result!.AssetId, Is.EqualTo(4));
                Assert.That(result.ProjectId, Is.EqualTo(7));
                Assert.That(result.AssetName, Is.EqualTo("Bracket"));
                Assert.That(result.NextRevisionNumber, Is.EqualTo(4));
            });
        }

        [Test]
        public async Task GetAddRevisionViewModelAsync_UsesOneWhenRepositoryHasNoRevisionNumber()
        {
            Asset asset = CreateAsset(4, 9);
            assetRepositoryMock.Setup(repository => repository.GetForUserAsNoTrackingAsync(4, 9)).ReturnsAsync(asset);
            revisionRepositoryMock.Setup(repository => repository.GetNextRevisionNumberAsync(4)).ReturnsAsync((int?)null);

            AddRevisionViewModel? result = await service.GetAddRevisionViewModelAsync(4, 9);

            Assert.That(result!.NextRevisionNumber, Is.EqualTo(1));
        }

        [Test]
        public async Task CreateRevisionAsync_ReturnsFalseWithoutSavingFileWhenAssetIsMissing()
        {
            AddRevisionViewModel model = CreateAddRevisionViewModel(4);
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync((Asset?)null);

            bool result = await service.CreateRevisionAsync(model, null, 9);

            Assert.That(result, Is.False);
            fileStorageServiceMock.Verify(storage => storage.SaveAsync(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task CreateRevisionAsync_CreatesRevisionAndSetsAssetCurrentRevision()
        {
            const int userId = 9;
            Asset asset = CreateAsset(4, userId);
            AddRevisionViewModel model = CreateAddRevisionViewModel(4, "folder/MODEL.OBJ");
            Revision? addedRevision = null;
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, userId)).ReturnsAsync(asset);
            revisionRepositoryMock.Setup(repository => repository.GetNextRevisionNumberAsync(4)).ReturnsAsync(3);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/4")).ReturnsAsync("assets/4/model.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision =>
                {
                    revision.RevisionId = 14;
                    addedRevision = revision;
                });
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            DateTime startedAt = DateTime.UtcNow;
            bool result = await service.CreateRevisionAsync(model, null, userId);
            DateTime finishedAt = DateTime.UtcNow;

            Assert.That(result, Is.True);
            Assert.That(addedRevision, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(addedRevision!.AssetId, Is.EqualTo(4));
                Assert.That(addedRevision.FilePath, Is.EqualTo("assets/4/model.obj"));
                Assert.That(addedRevision.FileExtension, Is.EqualTo(".obj"));
                Assert.That(addedRevision.OriginalFileName, Is.EqualTo("MODEL.OBJ"));
                Assert.That(addedRevision.FileSizeBytes, Is.EqualTo(model.File.Length));
                Assert.That(addedRevision.RevisionNumber, Is.EqualTo(4));
                Assert.That(addedRevision.UploadedByUserId, Is.EqualTo(userId));
                Assert.That(addedRevision.ChangeNotes, Is.EqualTo(model.ChangeNotes));
                Assert.That(addedRevision.UploadedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(addedRevision.UploadedOn, Is.InRange(startedAt, finishedAt));
                Assert.That(asset.CurrentRevision, Is.SameAs(addedRevision));
                Assert.That(asset.UpdatedOn!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(asset.UpdatedOn.Value, Is.InRange(startedAt, finishedAt));
            });
        }

        [Test]
        public void CreateRevisionAsync_DeletesUploadedFileAndRethrowsWhenSaveFails()
        {
            Asset asset = CreateAsset(4, 9);
            AddRevisionViewModel model = CreateAddRevisionViewModel(4);
            InvalidOperationException failure = new("save failed");
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync(asset);
            revisionRepositoryMock.Setup(repository => repository.GetNextRevisionNumberAsync(4)).ReturnsAsync(0);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/4")).ReturnsAsync("assets/4/upload.obj");
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ThrowsAsync(failure);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("assets/4/upload.obj")).Returns(true);

            InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CreateRevisionAsync(model, null, 9));

            Assert.That(thrown, Is.SameAs(failure));
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("assets/4/upload.obj"), Times.Once);
        }

        [Test]
        public async Task CreateRevisionAsync_LogsAndSuppressesThumbnailFailure()
        {
            Asset asset = CreateAsset(4, 9);
            AddRevisionViewModel model = CreateAddRevisionViewModel(4);
            ThumbnailUpload thumbnail = CreateThumbnail();
            InvalidOperationException failure = new("thumbnail failed");
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync(asset);
            revisionRepositoryMock.Setup(repository => repository.GetNextRevisionNumberAsync(4)).ReturnsAsync(0);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/4")).ReturnsAsync("assets/4/upload.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision => revision.RevisionId = 14);
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            thumbnailServiceMock.Setup(thumbnails => thumbnails.SaveAssetThumbnailAsync(14, thumbnail)).ThrowsAsync(failure);

            Assert.DoesNotThrowAsync(() => service.CreateRevisionAsync(model, thumbnail, 9));

            VerifyWarningLogged(14, failure);
        }

        [Test]
        public async Task GetEditFormAsync_ReturnsNullWithoutLoadingListsWhenAssetIsMissing()
        {
            assetRepositoryMock.Setup(repository => repository.GetForUserAsNoTrackingAsync(4, 9)).ReturnsAsync((Asset?)null);

            Assert.That(await service.GetEditFormAsync(4, 9), Is.Null);

            materialRepositoryMock.Verify(repository => repository.GetAllAsync(), Times.Never);
            projectRepositoryMock.Verify(repository => repository.GetAllExistingAsNoTrackingAsync(), Times.Never);
        }

        [Test]
        public async Task GetEditFormAsync_MapsAssetAndOnlyOwnedActiveProjectOptions()
        {
            Asset asset = CreateAsset(4, 9);
            asset.AssetName = "Bracket";
            asset.Description = "Description";
            asset.MaterialId = 3;
            asset.PartNumber = "PN-4";
            asset.ProjectId = 6;
            assetRepositoryMock.Setup(repository => repository.GetForUserAsNoTrackingAsync(4, 9)).ReturnsAsync(asset);
            materialRepositoryMock.Setup(repository => repository.GetAllAsync()).ReturnsAsync(new List<Material>
            {
                new() { MaterialId = 3, MaterialName = "Steel" },
                new() { MaterialId = 8, MaterialName = "Wood" }
            });
            projectRepositoryMock.Setup(repository => repository.GetAllExistingAsNoTrackingAsync()).ReturnsAsync(new List<Project>
            {
                CreateProject(6, 9, "Owned active"),
                CreateProject(7, 44, "Other owner's"),
                CreateProject(8, 9, "Owned deleted", isDeleted: true)
            });

            EditAssetViewModel? result = await service.GetEditFormAsync(4, 9);

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result!.AssetId, Is.EqualTo(4));
                Assert.That(result.AssetName, Is.EqualTo("Bracket"));
                Assert.That(result.Description, Is.EqualTo("Description"));
                Assert.That(result.MaterialId, Is.EqualTo(3));
                Assert.That(result.PartNumber, Is.EqualTo("PN-4"));
                Assert.That(result.ProjectId, Is.EqualTo(6));
                Assert.That(result.Materials!.Select(item => (item.Value, item.Text)), Is.EqualTo(new[]
                {
                    ("3", "Steel"), ("8", "Wood")
                }));
                Assert.That(result.Projects!.Select(item => (item.Value, item.Text)), Is.EqualTo(new[]
                {
                    ("6", "Owned active")
                }));
            });
        }

        [Test]
        public async Task EditAsync_ReturnsFalseWhenAssetIsMissingWithoutCheckingProject()
        {
            EditAssetViewModel model = CreateEditAssetViewModel(4, 6);
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync((Asset?)null);

            bool result = await service.EditAsync(model, 9);

            Assert.That(result, Is.False);
            projectRepositoryMock.Verify(repository => repository.ExistsAndBelongsToUserAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
            assetRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditAsync_ReturnsFalseWithoutMutationWhenProjectIsNotOwned()
        {
            Asset asset = CreateAsset(4, 9);
            EditAssetViewModel model = CreateEditAssetViewModel(4, 70);
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync(asset);
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(70, 9)).ReturnsAsync(false);

            bool result = await service.EditAsync(model, 9);

            Assert.That(result, Is.False);
            Assert.That(asset.AssetName, Is.EqualTo("Asset"));
            assetRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditAsync_UpdatesFieldsAndUtcTimestampWhenAssetAndProjectAreValid()
        {
            Asset asset = CreateAsset(4, 9);
            EditAssetViewModel model = CreateEditAssetViewModel(4, 70);
            model.PartNumber = "PN-70";
            model.AssetName = "Updated asset";
            model.Description = "Updated description";
            model.MaterialId = 12;
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync(asset);
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(70, 9)).ReturnsAsync(true);
            assetRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            DateTime startedAt = DateTime.UtcNow;
            bool result = await service.EditAsync(model, 9);
            DateTime finishedAt = DateTime.UtcNow;

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.True);
                Assert.That(asset.PartNumber, Is.EqualTo("PN-70"));
                Assert.That(asset.AssetName, Is.EqualTo("Updated asset"));
                Assert.That(asset.Description, Is.EqualTo("Updated description"));
                Assert.That(asset.MaterialId, Is.EqualTo(12));
                Assert.That(asset.ProjectId, Is.EqualTo(70));
                Assert.That(asset.UpdatedOn, Is.Not.Null);
                Assert.That(asset.UpdatedOn!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(asset.UpdatedOn.Value, Is.InRange(startedAt, finishedAt));
            });
            assetRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task GetMaterialsAsync_MapsAllMaterialsToSelectionItems()
        {
            materialRepositoryMock.Setup(repository => repository.GetAllAsync()).ReturnsAsync(new List<Material>
            {
                new() { MaterialId = 3, MaterialName = "Steel" },
                new() { MaterialId = 8, MaterialName = "Wood" }
            });

            IEnumerable<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> result = await service.GetMaterialsAsync();

            Assert.That(result.Select(item => (item.Value, item.Text)), Is.EqualTo(new[]
            {
                ("3", "Steel"), ("8", "Wood")
            }));
        }

        [Test]
        public async Task GetProjectsAsync_ReturnsOnlyProjectsOwnedByUserThatAreNotDeleted()
        {
            projectRepositoryMock.Setup(repository => repository.GetAllExistingAsNoTrackingAsync()).ReturnsAsync(new List<Project>
            {
                CreateProject(6, 9, "Owned active"),
                CreateProject(7, 44, "Other owner's"),
                CreateProject(8, 9, "Owned deleted", isDeleted: true)
            });

            IEnumerable<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> result = await service.GetProjectsAsync(9);

            Assert.That(result.Select(item => (item.Value, item.Text)), Is.EqualTo(new[]
            {
                ("6", "Owned active")
            }));
        }

        [Test]
        public async Task GetReplaceAssetFileViewModelAsync_ReturnsNullWhenAssetIsMissing()
        {
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync((Asset?)null);

            Assert.That(await service.GetReplaceAssetFileViewModelAsync(4, 9), Is.Null);
        }

        [Test]
        public async Task GetReplaceAssetFileViewModelAsync_MapsAssetIdentityAndName()
        {
            Asset asset = CreateAsset(4, 9);
            asset.AssetName = "Bracket";
            assetRepositoryMock.Setup(repository => repository.GetForUserAsync(4, 9)).ReturnsAsync(asset);

            ReplaceAssetFileViewModel? result = await service.GetReplaceAssetFileViewModelAsync(4, 9);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.AssetId, Is.EqualTo(4));
            Assert.That(result.AssetName, Is.EqualTo("Bracket"));
        }

        [Test]
        public async Task ReplaceAssetFileAsync_ReturnsFalseWhenAssetIsMissingWithoutSavingFile()
        {
            ReplaceAssetFileViewModel model = CreateReplaceAssetFileViewModel(4);
            assetRepositoryMock.Setup(repository => repository.GetWithRevisionsForUserAsync(4, 9)).ReturnsAsync((Asset?)null);

            Assert.That(await service.ReplaceAssetFileAsync(4, 9, model, null), Is.False);
            fileStorageServiceMock.Verify(storage => storage.SaveAsync(It.IsAny<IFormFile>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task ReplaceAssetFileAsync_ReplacesRevisionAndDeletesOldFilesAfterPersistence()
        {
            const int userId = 9;
            Asset asset = CreateAsset(4, userId);
            Revision oldRevision1 = CreateRevision(11, 1, null, null);
            oldRevision1.FilePath = "old/one.obj";
            oldRevision1.ThumbnailPath = "old/one.png";
            Revision oldRevision2 = CreateRevision(12, 2, null, null);
            oldRevision2.FilePath = "old/two.obj";
            oldRevision2.ThumbnailPath = string.Empty;
            Revision oldRevision3 = CreateRevision(13, 3, null, null);
            oldRevision3.FilePath = "old/three.obj";
            oldRevision3.ThumbnailPath = null;
            asset.Revisions = new List<Revision> { oldRevision1, oldRevision2, oldRevision3 };
            ReplaceAssetFileViewModel model = CreateReplaceAssetFileViewModel(4, "folder/NEW.STL");
            Revision? newRevision = null;
            List<string> calls = new();
            assetRepositoryMock.Setup(repository => repository.GetWithRevisionsForUserAsync(4, userId)).ReturnsAsync(asset);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/4"))
                .Callback(() => calls.Add("save-new-file"))
                .ReturnsAsync("assets/4/new.stl");
            assetRepositoryMock.Setup(repository => repository.SaveChangesAsync())
                .Callback(() => calls.Add("save-asset"))
                .ReturnsAsync(1);
            revisionRepositoryMock.Setup(repository => repository.RemoveRange(It.IsAny<IEnumerable<Revision>>()))
                .Callback<IEnumerable<Revision>>(_ => calls.Add("remove-old-revisions"));
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision =>
                {
                    revision.RevisionId = 21;
                    newRevision = revision;
                    calls.Add("add-new-revision");
                });
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync())
                .Callback(() => calls.Add("save-revision"))
                .ReturnsAsync(1);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile(It.IsAny<string>()))
                .Callback<string>(_ => calls.Add("delete-old-file"))
                .Returns(false);
            thumbnailServiceMock.Setup(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>()))
                .Callback<string?>(_ => calls.Add("delete-old-thumbnail"))
                .Returns(false);

            DateTime startedAt = DateTime.UtcNow;
            bool result = await service.ReplaceAssetFileAsync(4, userId, model, null);
            DateTime finishedAt = DateTime.UtcNow;

            Assert.That(result, Is.True);
            Assert.That(newRevision, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(newRevision!.AssetId, Is.EqualTo(4));
                Assert.That(newRevision.FilePath, Is.EqualTo("assets/4/new.stl"));
                Assert.That(newRevision.FileExtension, Is.EqualTo(".stl"));
                Assert.That(newRevision.OriginalFileName, Is.EqualTo("NEW.STL"));
                Assert.That(newRevision.FileSizeBytes, Is.EqualTo(model.File.Length));
                Assert.That(newRevision.RevisionNumber, Is.EqualTo(1));
                Assert.That(newRevision.UploadedByUserId, Is.EqualTo(userId));
                Assert.That(newRevision.ChangeNotes, Is.EqualTo("Initial revision [File Replaced]"));
                Assert.That(newRevision.UploadedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(newRevision.UploadedOn, Is.InRange(startedAt, finishedAt));
                Assert.That(asset.CurrentRevision, Is.SameAs(newRevision));
                Assert.That(asset.UpdatedOn!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(asset.UpdatedOn.Value, Is.InRange(startedAt, finishedAt));
                Assert.That(calls.Take(5), Is.EqualTo(new[]
                {
                    "save-new-file", "save-asset", "remove-old-revisions", "add-new-revision", "save-revision"
                }));
                Assert.That(calls.Count(call => call == "delete-old-file"), Is.EqualTo(3));
                Assert.That(calls.Count(call => call == "delete-old-thumbnail"), Is.EqualTo(1));
            });
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/one.obj"), Times.Once);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/two.obj"), Times.Once);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("old/three.obj"), Times.Once);
            thumbnailServiceMock.Verify(thumbnails => thumbnails.DeleteThumbnail("old/one.png"), Times.Once);
        }

        [Test]
        public void ReplaceAssetFileAsync_DeletesNewFileAndRethrowsWhenPersistenceFails()
        {
            Asset asset = CreateAsset(4, 9);
            asset.Revisions = new List<Revision> { CreateRevision(11, 1, null, null) };
            ReplaceAssetFileViewModel model = CreateReplaceAssetFileViewModel(4);
            InvalidOperationException failure = new("persistence failed");
            assetRepositoryMock.Setup(repository => repository.GetWithRevisionsForUserAsync(4, 9)).ReturnsAsync(asset);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/4")).ReturnsAsync("assets/4/new.obj");
            assetRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ThrowsAsync(failure);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile("assets/4/new.obj")).Returns(true);

            InvalidOperationException? thrown = Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReplaceAssetFileAsync(4, 9, model, null));

            Assert.That(thrown, Is.SameAs(failure));
            fileStorageServiceMock.Verify(storage => storage.DeleteFile("assets/4/new.obj"), Times.Once);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.Is<string>(path => path.StartsWith("old/"))), Times.Never);
        }

        [Test]
        public async Task ReplaceAssetFileAsync_SavesOptionalThumbnailForReplacement()
        {
            Asset asset = CreateAsset(4, 9);
            ReplaceAssetFileViewModel model = CreateReplaceAssetFileViewModel(4);
            ThumbnailUpload thumbnail = CreateThumbnail();
            assetRepositoryMock.Setup(repository => repository.GetWithRevisionsForUserAsync(4, 9)).ReturnsAsync(asset);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/4")).ReturnsAsync("assets/4/new.obj");
            assetRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision => revision.RevisionId = 21);
            revisionRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            thumbnailServiceMock.Setup(thumbnails => thumbnails.SaveAssetThumbnailAsync(21, thumbnail)).ReturnsAsync("thumbs/21.png");

            bool result = await service.ReplaceAssetFileAsync(4, 9, model, thumbnail);

            Assert.That(result, Is.True);
            thumbnailServiceMock.Verify(thumbnails => thumbnails.SaveAssetThumbnailAsync(21, thumbnail), Times.Once);
        }

        [Test]
        public async Task DeleteAssetPermanently_ReturnsFalseWhenAssetIsMissingWithoutDeletingFiles()
        {
            assetRepositoryMock.Setup(repository => repository.GetWithRevisionsForUserAsync(4, 9)).ReturnsAsync((Asset?)null);

            Assert.That(await service.DeleteAssetPermanently(4, 9), Is.False);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Never);
            assetRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteAssetPermanently_AttemptsAllCleanupAndDoesNotMutateDatabaseWhenAnyDeleteFails()
        {
            Asset asset = CreateAsset(4, 9);
            asset.CurrentRevisionId = 12;
            asset.Revisions = new List<Revision>
            {
                CreateRevision(11, 1, null, null, "files/one.obj", "thumbs/one.png"),
                CreateRevision(12, 2, null, null, "files/two.obj", " "),
                CreateRevision(13, 3, null, null, "files/three.obj"),
                CreateRevision(14, 4, null, null, "files/four.obj", string.Empty)
            };
            assetRepositoryMock.Setup(repository => repository.GetWithRevisionsForUserAsync(4, 9)).ReturnsAsync(asset);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile(It.IsAny<string>()))
                .Returns<string>(path => path != "files/one.obj");
            thumbnailServiceMock.Setup(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>())).Returns(false);

            bool result = await service.DeleteAssetPermanently(4, 9);

            Assert.That(result, Is.False);
            fileStorageServiceMock.Verify(storage => storage.DeleteFile(It.IsAny<string>()), Times.Exactly(4));
            thumbnailServiceMock.Verify(thumbnails => thumbnails.DeleteThumbnail(It.IsAny<string?>()), Times.Once);
            Assert.That(asset.CurrentRevisionId, Is.EqualTo(12));
            assetRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
            assetRepositoryMock.Verify(repository => repository.Remove(It.IsAny<Asset>()), Times.Never);
            revisionRepositoryMock.Verify(repository => repository.RemoveRange(It.IsAny<IEnumerable<Revision>>()), Times.Never);
        }

        [Test]
        public async Task DeleteAssetPermanently_ClearsRevisionRemovesEntitiesAndSavesWhenCleanupSucceeds()
        {
            Asset asset = CreateAsset(4, 9);
            asset.CurrentRevisionId = 12;
            List<Revision> revisions = new()
            {
                CreateRevision(11, 1, null, null, "files/one.obj", "thumbs/one.png"),
                CreateRevision(12, 2, null, null, "files/two.obj")
            };
            asset.Revisions = revisions;
            List<string> calls = new();
            assetRepositoryMock.Setup(repository => repository.GetWithRevisionsForUserAsync(4, 9)).ReturnsAsync(asset);
            fileStorageServiceMock.Setup(storage => storage.DeleteFile(It.IsAny<string>()))
                .Callback<string>(_ => calls.Add("delete-file"))
                .Returns(true);
            thumbnailServiceMock.Setup(thumbnails => thumbnails.DeleteThumbnail("thumbs/one.png"))
                .Callback(() => calls.Add("delete-thumbnail"))
                .Returns(true);
            assetRepositoryMock.Setup(repository => repository.SaveChangesAsync())
                .Callback(() => calls.Add("save"))
                .ReturnsAsync(1);
            revisionRepositoryMock.Setup(repository => repository.RemoveRange(It.IsAny<IEnumerable<Revision>>()))
                .Callback<IEnumerable<Revision>>(_ => calls.Add("remove-revisions"));
            assetRepositoryMock.Setup(repository => repository.Remove(asset)).Callback(() => calls.Add("remove-asset"));

            bool result = await service.DeleteAssetPermanently(4, 9);

            Assert.That(result, Is.True);
            Assert.That(asset.CurrentRevisionId, Is.Null);
            Assert.That(calls.TakeLast(4), Is.EqualTo(new[] { "save", "remove-revisions", "remove-asset", "save" }));
            assetRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Exactly(2));
            revisionRepositoryMock.Verify(repository => repository.RemoveRange(It.Is<IEnumerable<Revision>>(items => items.SequenceEqual(revisions))), Times.Once);
            assetRepositoryMock.Verify(repository => repository.Remove(asset), Times.Once);
        }

        private static Asset CreateAsset(int assetId, int ownerId) => new()
        {
            AssetId = assetId,
            OwnerId = ownerId,
            ProjectId = 6,
            AssetName = "Asset",
            Status = Status.Draft,
            CreatedOn = DateTime.UtcNow,
            Project = CreateProject(6, ownerId, "Project"),
            Owner = new User { FirstName = "First", LastName = "Last" },
            Revisions = new List<Revision>()
        };

        private static EditAssetViewModel CreateEditAssetViewModel(int assetId, int projectId) => new()
        {
            AssetId = assetId,
            ProjectId = projectId,
            AssetName = "Updated asset",
            Description = "Updated description",
            PartNumber = "PN-1",
            MaterialId = 2
        };

        private static ReplaceAssetFileViewModel CreateReplaceAssetFileViewModel(int assetId, string fileName = "replacement.obj") => new()
        {
            AssetId = assetId,
            File = CreateFormFile(fileName, 456)
        };

        private static Project CreateProject(int projectId, int ownerId, string name, bool isDeleted = false) => new()
        {
            ProjectId = projectId,
            OwnerId = ownerId,
            ProjectName = name,
            CreatedOn = DateTime.UtcNow,
            Status = Status.Draft,
            IsDeleted = isDeleted,
            Assets = new List<Asset>()
        };

        private static Revision CreateRevision(
            int revisionId,
            int number,
            string? notes,
            User? uploader,
            string? filePath = null,
            string? thumbnailPath = null) => new()
        {
            RevisionId = revisionId,
            AssetId = 4,
            FilePath = filePath ?? $"assets/4/revision-{number}.obj",
            ThumbnailPath = thumbnailPath,
            FileExtension = ".obj",
            OriginalFileName = $"revision-{number}.obj",
            FileSizeBytes = revisionId * 10,
            RevisionNumber = number,
            UploadedOn = DateTime.UtcNow.AddDays(-number),
            UploadedByUserId = 9,
            UploadedByUser = uploader!,
            ChangeNotes = notes
        };

        private static AddRevisionViewModel CreateAddRevisionViewModel(int assetId, string fileName = "upload.obj") => new()
        {
            AssetId = assetId,
            ChangeNotes = "Revision notes",
            File = CreateFormFile(fileName, 123)
        };

        private static IFormFile CreateFormFile(string fileName, long length)
        {
            Mock<IFormFile> file = new();
            file.SetupGet(formFile => formFile.FileName).Returns(fileName);
            file.SetupGet(formFile => formFile.Length).Returns(length);
            return file.Object;
        }

        private static ThumbnailUpload CreateThumbnail() => new()
        {
            Content = new MemoryStream(),
            FileName = "thumbnail.png",
            Length = 10
        };

        private void VerifyWarningLogged(int revisionId, Exception exception)
        {
            loggerMock.Verify(logger => logger.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(revisionId.ToString())),
                exception,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
        }
    }
}