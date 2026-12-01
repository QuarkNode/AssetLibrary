using AssetLibrary.Data.Common;
using AssetLibrary.Data.Exceptions;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Data.Repositories.Contracts;
using AssetLibrary.Services.Contracts;
using AssetLibrary.Services.Models;
using AssetLibrary.Services.Models.Asset;
using AssetLibrary.Services.Models.Project;
using AssetLibrary.Services.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class ProjectServiceTests
    {
        private Mock<ILogger<ProjectService>> loggerMock = null!;
        private Mock<IFileStorageService> fileStorageServiceMock = null!;
        private Mock<IProjectRepository> projectRepositoryMock = null!;
        private Mock<IAssetRepository> assetRepositoryMock = null!;
        private Mock<IRevisionRepository> revisionRepositoryMock = null!;
        private Mock<IMaterialRepository> materialRepositoryMock = null!;
        private Mock<IThumbnailService> thumbnailServiceMock = null!;
        private ProjectService service = null!;

        [SetUp]
        public void SetUp()
        {
            loggerMock = new Mock<ILogger<ProjectService>>();
            fileStorageServiceMock = new Mock<IFileStorageService>();
            projectRepositoryMock = new Mock<IProjectRepository>();
            assetRepositoryMock = new Mock<IAssetRepository>();
            revisionRepositoryMock = new Mock<IRevisionRepository>();
            materialRepositoryMock = new Mock<IMaterialRepository>();
            thumbnailServiceMock = new Mock<IThumbnailService>();

            service = new ProjectService(
                loggerMock.Object,
                fileStorageServiceMock.Object,
                projectRepositoryMock.Object,
                assetRepositoryMock.Object,
                revisionRepositoryMock.Object,
                materialRepositoryMock.Object,
                thumbnailServiceMock.Object);
        }

        [Test]
        public async Task GetDetailsAsync_MapsProjectAndActiveAssets()
        {
            const int projectId = 12;
            const int userId = 34;
            Project project = CreateProject(projectId);
            project.OwnerId = userId;
            project.Owner = new User { FirstName = "Ada", LastName = "Lovelace" };
            project.ProjectName = "Project name";
            project.Description = "Project description";
            project.Status = Status.Released;
            project.CreatedOn = DateTime.UtcNow.AddDays(-1);

            Asset firstAsset = CreateAsset(1, "A-1", "First asset");
            firstAsset.Material = new Material { MaterialId = 5, MaterialName = "Aluminum" };
            firstAsset.CurrentRevision = new Revision
            {
                RevisionId = 11,
                RevisionNumber = 3,
                ThumbnailPath = "thumbs/first.png"
            };
            Asset deletedAsset = CreateAsset(2, "A-2", "Deleted asset");
            deletedAsset.IsDeleted = true;
            Asset lastAsset = CreateAsset(3, "A-3", "Last asset");
            project.Assets = new List<Asset> { firstAsset, deletedAsset, lastAsset };

            projectRepositoryMock
                .Setup(repository => repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(projectId, userId))
                .ReturnsAsync(project);

            ProjectDetailsViewModel? result = await service.GetDetailsAsync(projectId, userId);

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result!.ProjectId, Is.EqualTo(projectId));
                Assert.That(result.OwnerId, Is.EqualTo(userId));
                Assert.That(result.ProjectName, Is.EqualTo(project.ProjectName));
                Assert.That(result.Description, Is.EqualTo(project.Description));
                Assert.That(result.OwnerFirstName, Is.EqualTo("Ada"));
                Assert.That(result.OwnerLastName, Is.EqualTo("Lovelace"));
                Assert.That(result.CreatedOn, Is.EqualTo(project.CreatedOn));
                Assert.That(result.Status, Is.EqualTo(Status.Released));
                Assert.That(result.Assets.Select(asset => asset.AssetId), Is.EqualTo(new[] { 1, 3 }));
                Assert.That(result.Assets[0].PartNumber, Is.EqualTo("A-1"));
                Assert.That(result.Assets[0].AssetName, Is.EqualTo("First asset"));
                Assert.That(result.Assets[0].Status, Is.EqualTo(firstAsset.Status));
                Assert.That(result.Assets[0].MaterialName, Is.EqualTo("Aluminum"));
                Assert.That(result.Assets[0].CurrentRevisionNumber, Is.EqualTo(3));
                Assert.That(result.Assets[0].ThumbnailPath, Is.EqualTo("thumbs/first.png"));
                Assert.That(result.Assets[0].IsDeleted, Is.False);
            });

            projectRepositoryMock.Verify(
                repository => repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(projectId, userId),
                Times.Once);
        }

        [Test]
        public async Task GetDetailsAsync_ReturnsNullWhenProjectIsMissing()
        {
            projectRepositoryMock
                .Setup(repository => repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(10, 20))
                .ReturnsAsync((Project?)null);

            ProjectDetailsViewModel? result = await service.GetDetailsAsync(10, 20);

            Assert.That(result, Is.Null);
        }

        [Test]
        public void GetDetailsAsync_ThrowsWhenAssetsCollectionIsNull()
        {
            Project project = CreateProject(1);
            project.Assets = null!;
            projectRepositoryMock
                .Setup(repository => repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(1, 2))
                .ReturnsAsync(project);

            Assert.ThrowsAsync<Exception>(() => service.GetDetailsAsync(1, 2));
        }

        [Test]
        public void GetDetailsAsync_ThrowsWhenAssetsCollectionContainsNull()
        {
            Project project = CreateProject(1);
            project.Assets = new List<Asset> { null! };
            projectRepositoryMock
                .Setup(repository => repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(1, 2))
                .ReturnsAsync(project);

            Assert.ThrowsAsync<Exception>(() => service.GetDetailsAsync(1, 2));
        }

        [Test]
        public async Task GetDetailsAsync_MapsMissingOptionalAssetDataToNull()
        {
            Project project = CreateProject(1);
            project.Assets = new List<Asset> { CreateAsset(3, "A-3", "Asset") };
            projectRepositoryMock
                .Setup(repository => repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(1, 2))
                .ReturnsAsync(project);

            ProjectDetailsViewModel? result = await service.GetDetailsAsync(1, 2);

            Assert.That(result!.Assets.Single().MaterialName, Is.Null);
            Assert.That(result.Assets.Single().CurrentRevisionNumber, Is.Null);
            Assert.That(result.Assets.Single().ThumbnailPath, Is.Null);
        }

        [Test]
        public async Task GetUploadAssetViewModelAsync_MapsProjectsAndMaterials()
        {
            List<Project> projects = new()
            {
                CreateProject(2, "Alpha"),
                CreateProject(7, "Zulu")
            };
            List<Material> materials = new()
            {
                new Material { MaterialId = 4, MaterialName = "Steel" },
                new Material { MaterialId = 8, MaterialName = "Wood" }
            };
            projectRepositoryMock
                .Setup(repository => repository.GetByUserIdAndOrderedByNameAsNoTrackingAsync(19))
                .ReturnsAsync(projects);
            materialRepositoryMock.Setup(repository => repository.GetAllAsync()).ReturnsAsync(materials);

            UploadAssetViewModel result = await service.GetUploadAssetViewModelAsync(19);

            Assert.That(result.Projects!.Select(item => (item.Value, item.Text)), Is.EqualTo(new[]
            {
                ("2", "Alpha"),
                ("7", "Zulu")
            }));
            Assert.That(result.Materials!.Select(item => (item.Value, item.Text)), Is.EqualTo(new[]
            {
                ("4", "Steel"),
                ("8", "Wood")
            }));
            projectRepositoryMock.Verify(
                repository => repository.GetByUserIdAndOrderedByNameAsNoTrackingAsync(19),
                Times.Once);
            materialRepositoryMock.Verify(repository => repository.GetAllAsync(), Times.Once);
        }

        [Test]
        public async Task AddNewAssetUploadViewModelAsync_MapsRouteDataAndMaterials()
        {
            materialRepositoryMock
                .Setup(repository => repository.GetAllAsync())
                .ReturnsAsync(new List<Material>
                {
                    new() { MaterialId = 6, MaterialName = "Titanium" }
                });

            AddAssetViewModel result = await service.AddNewAssetUploadViewModelAsync(31, "Project 31");

            Assert.Multiple(() =>
            {
                Assert.That(result.ProjectId, Is.EqualTo(31));
                Assert.That(result.ProjectName, Is.EqualTo("Project 31"));
                Assert.That(result.Materials!.Select(item => (item.Value, item.Text)),
                    Is.EqualTo(new[] { ("6", "Titanium") }));
            });
            materialRepositoryMock.Verify(repository => repository.GetAllAsync(), Times.Once);
        }

        [Test]
        public async Task GetProjectNameAsync_ReturnsRepositoryResultAndPassesIdentifiers()
        {
            projectRepositoryMock
                .Setup(repository => repository.GetProjectNameAsNoTrackingAsync(4, 9))
                .ReturnsAsync("My project");

            string? result = await service.GetProjectNameAsync(4, 9);

            Assert.That(result, Is.EqualTo("My project"));
            projectRepositoryMock.Verify(repository => repository.GetProjectNameAsNoTrackingAsync(4, 9), Times.Once);
        }

        [Test]
        public async Task GetProjectNameAsync_ReturnsNullWhenRepositoryReturnsNull()
        {
            projectRepositoryMock
                .Setup(repository => repository.GetProjectNameAsNoTrackingAsync(4, 9))
                .ReturnsAsync((string?)null);

            Assert.That(await service.GetProjectNameAsync(4, 9), Is.Null);
        }

        [Test]
        public async Task GetProjectModelPathsAsync_ReturnsRepositoryResult()
        {
            List<string> paths = new() { "assets/1/model.obj", "assets/2/model.stl" };
            projectRepositoryMock.Setup(repository => repository.GetModelPathsAsync(4, 9)).ReturnsAsync(paths);

            List<string>? result = await service.GetProjectModelPathsAsync(4, 9);

            Assert.That(result, Is.SameAs(paths));
            projectRepositoryMock.Verify(repository => repository.GetModelPathsAsync(4, 9), Times.Once);
        }

        [Test]
        public async Task GetProjectModelPathsAsync_ReturnsNullWhenRepositoryReturnsNull()
        {
            projectRepositoryMock
                .Setup(repository => repository.GetModelPathsAsync(4, 9))
                .ReturnsAsync((List<string>?)null);

            Assert.That(await service.GetProjectModelPathsAsync(4, 9), Is.Null);
        }

        [Test]
        public void ProcessAssetUploadViewModelAsync_AddAsset_RejectsProjectNotOwnedByUser()
        {
            AddAssetViewModel model = CreateAddAssetViewModel(5);
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(5, 6)).ReturnsAsync(false);

            Assert.ThrowsAsync<InvalidOperationException>(() => service.ProcessAssetUploadViewModelAsync(model, null, 6));

            assetRepositoryMock.Verify(repository => repository.Add(It.IsAny<Asset>()), Times.Never);
            fileStorageServiceMock.Verify(
                storage => storage.SaveAsync(It.IsAny<IFormFile>(), It.IsAny<string>()),
                Times.Never);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task ProcessAssetUploadViewModelAsync_AddAsset_CreatesInitialRevisionAndAssignsIt()
        {
            const int userId = 7;
            const int projectId = 8;
            AddAssetViewModel model = CreateAddAssetViewModel(projectId, "folder/Model.OBJ");
            Asset? addedAsset = null;
            Revision? addedRevision = null;
            int? initialCurrentRevisionId = -1;
            List<string> calls = new();

            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(projectId, userId)).ReturnsAsync(true);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync())
                .Callback(() => calls.Add("save"))
                .ReturnsAsync(1);
            assetRepositoryMock.Setup(repository => repository.Add(It.IsAny<Asset>()))
                .Callback<Asset>(asset =>
                {
                    asset.AssetId = 101;
                    addedAsset = asset;
                    initialCurrentRevisionId = asset.CurrentRevisionId;
                    calls.Add("asset-add");
                });
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/101"))
                .Callback(() => calls.Add("file-save"))
                .ReturnsAsync("assets/101/model.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision =>
                {
                    revision.RevisionId = 202;
                    addedRevision = revision;
                    calls.Add("revision-add");
                });

            DateTime startedAt = DateTime.UtcNow;
            await service.ProcessAssetUploadViewModelAsync(model, null, userId);
            DateTime finishedAt = DateTime.UtcNow;

            Assert.That(addedAsset, Is.Not.Null);
            Assert.That(addedRevision, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(addedAsset!.ProjectId, Is.EqualTo(projectId));
                Assert.That(addedAsset.PartNumber, Is.EqualTo(model.PartNumber));
                Assert.That(addedAsset.AssetName, Is.EqualTo(model.AssetName));
                Assert.That(addedAsset.Description, Is.EqualTo(model.Description));
                Assert.That(addedAsset.MaterialId, Is.EqualTo(model.MaterialId));
                Assert.That(addedAsset.OwnerId, Is.EqualTo(userId));
                Assert.That(addedAsset.Status, Is.EqualTo(Status.Draft));
                Assert.That(initialCurrentRevisionId, Is.Null);
                Assert.That(addedAsset.CurrentRevisionId, Is.EqualTo(202));
                Assert.That(addedAsset.CreatedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(addedAsset.CreatedOn, Is.InRange(startedAt, finishedAt));
                Assert.That(addedRevision!.AssetId, Is.EqualTo(101));
                Assert.That(addedRevision.FilePath, Is.EqualTo("assets/101/model.obj"));
                Assert.That(addedRevision.FileExtension, Is.EqualTo(".obj"));
                Assert.That(addedRevision.FileSizeBytes, Is.EqualTo(model.File.Length));
                Assert.That(addedRevision.OriginalFileName, Is.EqualTo("Model.OBJ"));
                Assert.That(addedRevision.RevisionNumber, Is.EqualTo(1));
                Assert.That(addedRevision.UploadedByUserId, Is.EqualTo(userId));
                Assert.That(addedRevision.UploadedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(addedRevision.UploadedOn, Is.InRange(startedAt, finishedAt));
                Assert.That(addedRevision.ChangeNotes, Is.EqualTo("Initial upload"));
                Assert.That(calls, Is.EqualTo(new[] { "asset-add", "save", "file-save", "revision-add", "save", "save" }));
            });

            thumbnailServiceMock.Verify(
                thumbnailService => thumbnailService.SaveAssetThumbnailAsync(It.IsAny<int>(), It.IsAny<ThumbnailUpload>()),
                Times.Never);
        }

        [Test]
        public async Task ProcessAssetUploadViewModelAsync_AddAsset_SavesOptionalThumbnail()
        {
            const int projectId = 8;
            const int userId = 7;
            AddAssetViewModel model = CreateAddAssetViewModel(projectId);
            ThumbnailUpload thumbnail = CreateThumbnail();
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(projectId, userId)).ReturnsAsync(true);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            assetRepositoryMock.Setup(repository => repository.Add(It.IsAny<Asset>()))
                .Callback<Asset>(asset => asset.AssetId = 101);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/101"))
                .ReturnsAsync("assets/101/model.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision => revision.RevisionId = 202);
            thumbnailServiceMock
                .Setup(thumbnailService => thumbnailService.SaveAssetThumbnailAsync(202, thumbnail))
                .ReturnsAsync("thumbnails/202.png");

            await service.ProcessAssetUploadViewModelAsync(model, thumbnail, userId);

            thumbnailServiceMock.Verify(thumbnailService => thumbnailService.SaveAssetThumbnailAsync(202, thumbnail), Times.Once);
        }

        [Test]
        public void ProcessAssetUploadViewModelAsync_AddAsset_LogsAndSuppressesThumbnailFailure()
        {
            const int projectId = 8;
            const int userId = 7;
            const int revisionId = 202;
            AddAssetViewModel model = CreateAddAssetViewModel(projectId);
            ThumbnailUpload thumbnail = CreateThumbnail();
            Exception failure = new InvalidOperationException("thumbnail error");
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(projectId, userId)).ReturnsAsync(true);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            assetRepositoryMock.Setup(repository => repository.Add(It.IsAny<Asset>()))
                .Callback<Asset>(asset => asset.AssetId = 101);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/101"))
                .ReturnsAsync("assets/101/model.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision => revision.RevisionId = revisionId);
            thumbnailServiceMock
                .Setup(thumbnailService => thumbnailService.SaveAssetThumbnailAsync(revisionId, thumbnail))
                .ThrowsAsync(failure);

            Assert.DoesNotThrowAsync(() => service.ProcessAssetUploadViewModelAsync(model, thumbnail, userId));

            loggerMock.Verify(logger => logger.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(revisionId.ToString())),
                failure,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
        }

        [Test]
        public void ProcessAssetUploadViewModelAsync_Upload_NewProjectAtLimitThrowsWithoutCreatingEntities()
        {
            UploadAssetViewModel model = CreateUploadAssetViewModel(isNewProject: true);
            projectRepositoryMock.Setup(repository => repository.CountByOwnerAsync(7)).ReturnsAsync(ViewModelValidation.ProjectsMaxLength);

            ProjectLimitExceededException? exception = Assert.ThrowsAsync<ProjectLimitExceededException>(
                () => service.ProcessAssetUploadViewModelAsync(model, null, 7));

            Assert.That(exception!.Message, Does.Contain(ViewModelValidation.ProjectsMaxLength.ToString()));
            projectRepositoryMock.Verify(repository => repository.Add(It.IsAny<Project>()), Times.Never);
            assetRepositoryMock.Verify(repository => repository.Add(It.IsAny<Asset>()), Times.Never);
            fileStorageServiceMock.Verify(
                storage => storage.SaveAsync(It.IsAny<IFormFile>(), It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task ProcessAssetUploadViewModelAsync_Upload_CreatesNewProjectAssetAndInitialRevision()
        {
            const int userId = 7;
            const int projectId = 31;
            UploadAssetViewModel model = CreateUploadAssetViewModel(isNewProject: true);
            Project? addedProject = null;
            Asset? addedAsset = null;
            Revision? addedRevision = null;
            int? initialCurrentRevisionId = -1;
            List<string> calls = new();
            projectRepositoryMock.Setup(repository => repository.CountByOwnerAsync(userId))
                .Callback(() => calls.Add("count"))
                .ReturnsAsync(0);
            projectRepositoryMock.Setup(repository => repository.Add(It.IsAny<Project>()))
                .Callback<Project>(project =>
                {
                    project.ProjectId = projectId;
                    addedProject = project;
                    calls.Add("project-add");
                });
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync())
                .Callback(() => calls.Add("save"))
                .ReturnsAsync(1);
            assetRepositoryMock.Setup(repository => repository.Add(It.IsAny<Asset>()))
                .Callback<Asset>(asset =>
                {
                    asset.AssetId = 41;
                    addedAsset = asset;
                    initialCurrentRevisionId = asset.CurrentRevisionId;
                    calls.Add("asset-add");
                });
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/41"))
                .Callback(() => calls.Add("file-save"))
                .ReturnsAsync("assets/41/uploaded.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision =>
                {
                    revision.RevisionId = 51;
                    addedRevision = revision;
                    calls.Add("revision-add");
                });

            DateTime startedAt = DateTime.UtcNow;
            int result = await service.ProcessAssetUploadViewModelAsync(model, null, userId);
            DateTime finishedAt = DateTime.UtcNow;

            Assert.That(result, Is.EqualTo(projectId));
            Assert.That(addedProject, Is.Not.Null);
            Assert.That(addedAsset, Is.Not.Null);
            Assert.That(addedRevision, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(addedProject!.ProjectName, Is.EqualTo(model.NewProjectName));
                Assert.That(addedProject.Description, Is.EqualTo(model.NewProjectDescription));
                Assert.That(addedProject.OwnerId, Is.EqualTo(userId));
                Assert.That(addedProject.Status, Is.EqualTo(Status.Draft));
                Assert.That(addedProject.CreatedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(addedProject.CreatedOn, Is.InRange(startedAt, finishedAt));
                Assert.That(addedAsset!.ProjectId, Is.EqualTo(projectId));
                Assert.That(addedAsset.PartNumber, Is.EqualTo(model.PartNumber));
                Assert.That(addedAsset.AssetName, Is.EqualTo(model.AssetName));
                Assert.That(addedAsset.Description, Is.EqualTo(model.Description));
                Assert.That(addedAsset.MaterialId, Is.EqualTo(model.MaterialId));
                Assert.That(addedAsset.OwnerId, Is.EqualTo(userId));
                Assert.That(addedAsset.Status, Is.EqualTo(Status.Draft));
                Assert.That(initialCurrentRevisionId, Is.Null);
                Assert.That(addedAsset.CreatedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(addedAsset.CreatedOn, Is.InRange(startedAt, finishedAt));
                Assert.That(addedAsset.CurrentRevisionId, Is.EqualTo(51));
                Assert.That(addedRevision!.AssetId, Is.EqualTo(41));
                Assert.That(addedRevision.FilePath, Is.EqualTo("assets/41/uploaded.obj"));
                Assert.That(addedRevision.FileSizeBytes, Is.EqualTo(model.File.Length));
                Assert.That(addedRevision.RevisionNumber, Is.EqualTo(1));
                Assert.That(addedRevision.FileExtension, Is.EqualTo(".obj"));
                Assert.That(addedRevision.OriginalFileName, Is.EqualTo("uploaded.obj"));
                Assert.That(addedRevision.UploadedByUserId, Is.EqualTo(userId));
                Assert.That(addedRevision.UploadedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(addedRevision.UploadedOn, Is.InRange(startedAt, finishedAt));
                Assert.That(addedRevision.ChangeNotes, Is.EqualTo("Initial upload"));
                Assert.That(calls, Is.EqualTo(new[]
                {
                    "count", "project-add", "save", "asset-add", "save", "file-save", "revision-add", "save", "save"
                }));
            });
        }

        [Test]
        public void ProcessAssetUploadViewModelAsync_Upload_RejectsExistingProjectNotOwnedByUser()
        {
            UploadAssetViewModel model = CreateUploadAssetViewModel(isNewProject: false);
            model.ProjectId = 99;
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(99, 7)).ReturnsAsync(false);

            Assert.ThrowsAsync<InvalidOperationException>(() => service.ProcessAssetUploadViewModelAsync(model, null, 7));

            assetRepositoryMock.Verify(repository => repository.Add(It.IsAny<Asset>()), Times.Never);
            fileStorageServiceMock.Verify(
                storage => storage.SaveAsync(It.IsAny<IFormFile>(), It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task ProcessAssetUploadViewModelAsync_Upload_UsesOwnedExistingProjectAndReturnsItsId()
        {
            const int userId = 7;
            const int projectId = 99;
            UploadAssetViewModel model = CreateUploadAssetViewModel(isNewProject: false);
            model.ProjectId = projectId;
            Asset? addedAsset = null;
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(projectId, userId)).ReturnsAsync(true);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            assetRepositoryMock.Setup(repository => repository.Add(It.IsAny<Asset>()))
                .Callback<Asset>(asset =>
                {
                    asset.AssetId = 41;
                    addedAsset = asset;
                });
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/41"))
                .ReturnsAsync("assets/41/uploaded.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision => revision.RevisionId = 51);

            int result = await service.ProcessAssetUploadViewModelAsync(model, null, userId);

            Assert.That(result, Is.EqualTo(projectId));
            Assert.That(addedAsset!.ProjectId, Is.EqualTo(projectId));
            projectRepositoryMock.Verify(repository => repository.CountByOwnerAsync(It.IsAny<int>()), Times.Never);
        }

        [Test]
        public async Task ProcessAssetUploadViewModelAsync_Upload_SavesOptionalThumbnail()
        {
            const int userId = 7;
            const int projectId = 99;
            UploadAssetViewModel model = CreateUploadAssetViewModel(isNewProject: false);
            model.ProjectId = projectId;
            ThumbnailUpload thumbnail = CreateThumbnail();
            projectRepositoryMock.Setup(repository => repository.ExistsAndBelongsToUserAsync(projectId, userId)).ReturnsAsync(true);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);
            assetRepositoryMock.Setup(repository => repository.Add(It.IsAny<Asset>()))
                .Callback<Asset>(asset => asset.AssetId = 41);
            fileStorageServiceMock.Setup(storage => storage.SaveAsync(model.File, "assets/41"))
                .ReturnsAsync("assets/41/uploaded.obj");
            revisionRepositoryMock.Setup(repository => repository.Add(It.IsAny<Revision>()))
                .Callback<Revision>(revision => revision.RevisionId = 51);

            await service.ProcessAssetUploadViewModelAsync(model, thumbnail, userId);

            thumbnailServiceMock.Verify(
                thumbnailService => thumbnailService.SaveAssetThumbnailAsync(51, thumbnail),
                Times.Once);
        }

        [Test]
        public async Task DeleteProjectAsync_ReturnsFalseWithoutSavingWhenProjectIsMissing()
        {
            projectRepositoryMock.Setup(repository => repository.GetByIdAndUserAsync(2, 3)).ReturnsAsync((Project?)null);

            bool result = await service.DeleteProjectAsync(2, 3);

            Assert.That(result, Is.False);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task DeleteProjectAsync_SoftDeletesProjectAndActiveAssetsWithSameUtcTime()
        {
            Project project = CreateProject(2);
            Asset activeAsset = CreateAsset(3, "A-3", "Active");
            Asset alreadyDeletedAsset = CreateAsset(4, "A-4", "Already deleted");
            alreadyDeletedAsset.IsDeleted = true;
            DateTime previousDeletionTime = DateTime.UtcNow.AddDays(-2);
            alreadyDeletedAsset.DeletedOn = previousDeletionTime;
            project.Assets = new List<Asset> { activeAsset, alreadyDeletedAsset };
            projectRepositoryMock.Setup(repository => repository.GetByIdAndUserAsync(2, 3)).ReturnsAsync(project);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            DateTime before = DateTime.UtcNow;
            bool result = await service.DeleteProjectAsync(2, 3);
            DateTime after = DateTime.UtcNow;

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.True);
                Assert.That(project.IsDeleted, Is.True);
                Assert.That(project.DeletedOn, Is.Not.Null);
                Assert.That(project.DeletedOn!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(project.DeletedOn.Value, Is.InRange(before, after));
                Assert.That(activeAsset.IsDeleted, Is.True);
                Assert.That(activeAsset.DeletedOn, Is.EqualTo(project.DeletedOn));
                Assert.That(alreadyDeletedAsset.DeletedOn, Is.EqualTo(previousDeletionTime));
                Assert.That(alreadyDeletedAsset.IsDeleted, Is.True);
            });
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        [Test]
        public async Task GetEditFormAsync_ReturnsNullWhenProjectIsMissing()
        {
            projectRepositoryMock.Setup(repository => repository.GetByIdAndUserAsync(2, 3)).ReturnsAsync((Project?)null);

            Assert.That(await service.GetEditFormAsync(2, 3), Is.Null);
        }

        [Test]
        public async Task GetEditFormAsync_MapsEditableProjectFields()
        {
            Project project = CreateProject(2);
            project.ProjectName = "Name";
            project.Description = "Description";
            project.Status = Status.InReview;
            projectRepositoryMock.Setup(repository => repository.GetByIdAndUserAsync(2, 3)).ReturnsAsync(project);

            EditProjectViewModel? result = await service.GetEditFormAsync(2, 3);

            Assert.Multiple(() =>
            {
                Assert.That(result!.ProjectId, Is.EqualTo(project.ProjectId));
                Assert.That(result.ProjectName, Is.EqualTo(project.ProjectName));
                Assert.That(result.Description, Is.EqualTo(project.Description));
                Assert.That(result.Status, Is.EqualTo(project.Status));
            });
        }

        [Test]
        public async Task EditAsync_ReturnsFalseWithoutSavingWhenProjectIsMissing()
        {
            EditProjectViewModel model = CreateEditProjectViewModel(2);
            projectRepositoryMock.Setup(repository => repository.GetByIdAndUserAsync(2, 3)).ReturnsAsync((Project?)null);

            bool result = await service.EditAsync(model, 3);

            Assert.That(result, Is.False);
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Never);
        }

        [Test]
        public async Task EditAsync_UpdatesProjectAndPersistsChanges()
        {
            Project project = CreateProject(2);
            EditProjectViewModel model = CreateEditProjectViewModel(2);
            model.ProjectName = "Updated name";
            model.Description = "Updated description";
            model.Status = Status.Released;
            projectRepositoryMock.Setup(repository => repository.GetByIdAndUserAsync(2, 3)).ReturnsAsync(project);
            projectRepositoryMock.Setup(repository => repository.SaveChangesAsync()).ReturnsAsync(1);

            DateTime before = DateTime.UtcNow;
            bool result = await service.EditAsync(model, 3);
            DateTime after = DateTime.UtcNow;

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.True);
                Assert.That(project.ProjectName, Is.EqualTo(model.ProjectName));
                Assert.That(project.Description, Is.EqualTo(model.Description));
                Assert.That(project.Status, Is.EqualTo(model.Status));
                Assert.That(project.UpdatedOn, Is.Not.Null);
                Assert.That(project.UpdatedOn!.Value.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(project.UpdatedOn.Value, Is.InRange(before, after));
            });
            projectRepositoryMock.Verify(repository => repository.SaveChangesAsync(), Times.Once);
        }

        private static Project CreateProject(int id, string name = "Project") => new()
        {
            ProjectId = id,
            OwnerId = id,
            ProjectName = name,
            CreatedOn = DateTime.UtcNow,
            Status = Status.Draft,
            Owner = new User(),
            Assets = new List<Asset>()
        };

        private static Asset CreateAsset(int id, string partNumber, string name) => new()
        {
            AssetId = id,
            PartNumber = partNumber,
            AssetName = name,
            Status = Status.Draft,
            IsDeleted = false
        };

        private static AddAssetViewModel CreateAddAssetViewModel(int projectId, string fileName = "upload.obj") => new()
        {
            ProjectId = projectId,
            PartNumber = "PN-1",
            AssetName = "Uploaded asset",
            Description = "Asset description",
            MaterialId = 4,
            File = CreateFormFile(fileName, 123)
        };

        private static UploadAssetViewModel CreateUploadAssetViewModel(bool isNewProject) => new()
        {
            IsNewProject = isNewProject,
            NewProjectName = isNewProject ? "New project" : null,
            NewProjectDescription = isNewProject ? "New project description" : null,
            ProjectId = isNewProject ? null : 99,
            PartNumber = "PN-2",
            AssetName = "Upload asset",
            Description = "Upload description",
            MaterialId = 8,
            File = CreateFormFile("folder/uploaded.obj", 456)
        };

        private static EditProjectViewModel CreateEditProjectViewModel(int projectId) => new()
        {
            ProjectId = projectId,
            ProjectName = "Project",
            Description = "Description",
            Status = Status.InReview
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
    }
}