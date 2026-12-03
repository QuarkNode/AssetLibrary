using AssetLibrary.Data;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Tests.Repositories
{
    [TestFixture]
    public class ProjectRepositoryTests
    {
        [Test]
        public async Task CountByOwnerAsync_CountsOnlyActiveProjectsForOwner()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            ProjectRepository repository = new(context);

            Assert.That(await repository.CountByOwnerAsync(10), Is.EqualTo(2));
            Assert.That(await repository.CountByOwnerAsync(99), Is.Zero);
        }

        [Test]
        public async Task ExistsAndBelongsToUserAsync_RequiresMatchingOwnerAndActiveProject()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            ProjectRepository repository = new(context);

            Assert.That(await repository.ExistsAndBelongsToUserAsync(20, 10), Is.True);
            Assert.That(await repository.ExistsAndBelongsToUserAsync(20, 11), Is.False);
            Assert.That(await repository.ExistsAndBelongsToUserAsync(22, 10), Is.False);
            Assert.That(await repository.ExistsAndBelongsToUserAsync(-1, 10), Is.False);
        }

        [Test]
        public async Task GetAllExistingAsNoTrackingAsync_ReturnsOnlyActiveProjectsWithoutTracking()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            List<Project> result = await repository.GetAllExistingAsNoTrackingAsync();

            Assert.That(result.Select(project => project.ProjectId), Is.EquivalentTo(new[] { 20, 21, 23 }));
            Assert.That(context.ChangeTracker.Entries<Project>(), Is.Empty);
        }

        [Test]
        public async Task GetSoftDeletedProjectsByUserIdAsNoTrackingAsync_FiltersByOwnerAndIncludesAssets()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            List<Project> result = await repository.GetSoftDeletedProjectsByUserIdAsNoTrackingAsync(10);

            Assert.That(result.Select(project => project.ProjectId), Is.EqualTo(new[] { 22 }));
            Assert.That(result[0].Assets, Has.Count.EqualTo(1));
            Assert.That(context.ChangeTracker.Entries<Project>(), Is.Empty);
            Assert.That(await repository.GetSoftDeletedProjectsByUserIdAsNoTrackingAsync(11), Is.Empty);
        }

        [Test]
        public async Task GetByUserIdAndOrderedByNameAsNoTrackingAsync_FiltersOrdersAndIncludesAssets()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            List<Project> result = await repository.GetByUserIdAndOrderedByNameAsNoTrackingAsync(10);

            Assert.That(result.Select(project => project.ProjectName), Is.EqualTo(new[] { "Alpha", "Zulu" }));
            Assert.That(result[1].Assets, Has.Count.EqualTo(2));
            Assert.That(context.ChangeTracker.Entries<Project>(), Is.Empty);
        }

        [Test]
        public async Task GetByIdAndUserAsync_AndGetDeletedByIdAndUserAsync_ReturnCorrectStateAndIncludeAssets()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            ProjectRepository repository = new(context);

            Project? active = await repository.GetByIdAndUserAsync(20, 10);
            Project? deleted = await repository.GetDeletedByIdAndUserAsync(22, 10);

            Assert.Multiple(() =>
            {
                Assert.That(active, Is.Not.Null);
                Assert.That(active!.Assets, Has.Count.EqualTo(2));
                Assert.That(deleted, Is.Not.Null);
                Assert.That(deleted!.Assets, Has.Count.EqualTo(1));
            });
            Assert.That(await repository.GetByIdAndUserAsync(20, 11), Is.Null);
            Assert.That(await repository.GetDeletedByIdAndUserAsync(20, 10), Is.Null);
        }

        [Test]
        public async Task GetByIdAsNoTrackingAsync_ReturnsActiveProjectWithoutTracking()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            Project? result = await repository.GetByIdAsNoTrackingAsync(20);

            Assert.That(result, Is.Not.Null);
            Assert.That(context.ChangeTracker.Entries<Project>(), Is.Empty);
            Assert.That(await repository.GetByIdAsNoTrackingAsync(22), Is.Null);
        }

        [Test]
        public async Task GetDeletedProjectDetailsByIdAsNoTrackingAsync_LoadsDeletedProjectGraph()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            Project? result = await repository.GetDeletedProjectDetailsByIdAsNoTrackingAsync(22, 10);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Owner.Id, Is.EqualTo(10));
            Assert.That(result.Assets.Single().Revisions.Single().FilePath, Is.EqualTo("/models/deleted.step"));
            Assert.That(result.Assets.Single().Material!.MaterialName, Is.EqualTo("Steel"));
            Assert.That(result.Assets.Single().CurrentRevision!.FilePath, Is.EqualTo("/models/deleted.step"));
            Assert.That(context.ChangeTracker.Entries<Project>(), Is.Empty);
            Assert.That(await repository.GetDeletedProjectDetailsByIdAsNoTrackingAsync(22, 11), Is.Null);
        }

        [Test]
        public async Task GetProjectDetailsByIdAsNoTrackingAsync_LoadsActiveProjectGraph()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            Project? result = await repository.GetProjectDetailsByIdAsNoTrackingAsync(20);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Owner.Id, Is.EqualTo(10));
            Assert.That(result.Assets.Single(asset => !asset.IsDeleted).Material!.MaterialName, Is.EqualTo("Steel"));
            Assert.That(result.Assets.Single(asset => !asset.IsDeleted).CurrentRevision!.FilePath, Is.EqualTo("/models/alpha.step"));
            Assert.That(context.ChangeTracker.Entries<Project>(), Is.Empty);
            Assert.That(await repository.GetProjectDetailsByIdAsNoTrackingAsync(22), Is.Null);
        }

        [Test]
        public async Task GetModelPathsAsync_ReturnsOnlyPathsForCurrentRevisionsOfActiveAssets()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            ProjectRepository repository = new(context);

            List<string>? result = await repository.GetModelPathsAsync(20, 10);

            Assert.That(result, Is.EqualTo(new[] { "/models/alpha.step" }));
            Assert.That(await repository.GetModelPathsAsync(20, 11), Is.Null);
            Assert.That(await repository.GetModelPathsAsync(22, 10), Is.Null);
        }

        [Test]
        public async Task GetProjectNameAsNoTrackingAsync_ReturnsNameForActiveOwnedProjectOnly()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            ProjectRepository repository = new(context);

            Assert.That(await repository.GetProjectNameAsNoTrackingAsync(20, 10), Is.EqualTo("Zulu"));
            Assert.That(await repository.GetProjectNameAsNoTrackingAsync(20, 11), Is.Null);
            Assert.That(await repository.GetProjectNameAsNoTrackingAsync(22, 10), Is.Null);
        }

        [Test]
        public async Task GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync_LoadsDeletedGraph()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            Project? result = await repository.GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(22, 10);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Assets.Single().Revisions.Single().FilePath, Is.EqualTo("/models/deleted.step"));
            Assert.That(await repository.GetDeletedWithAssetsAndRevisionsByProjectIdAndUserIdAsync(22, 11), Is.Null);
        }

        [Test]
        public async Task GetForThumbnailUpdateAsync_ReturnsTrackedProjectOrNull()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            Project? result = await repository.GetForThumbnailUpdateAsync(20);

            Assert.That(result, Is.Not.Null);
            Assert.That(context.Entry(result!).State, Is.EqualTo(EntityState.Unchanged));
            Assert.That(await repository.GetForThumbnailUpdateAsync(-1), Is.Null);
        }

        [Test]
        public async Task GetProjectDetailsByIdAndUserAsNoTrackingAsync_RequiresOwnerAndLoadsGraph()
        {
            await using AssetLibraryDbContext context = await CreateSeededContextAsync();
            context.ChangeTracker.Clear();
            ProjectRepository repository = new(context);

            Project? result = await repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(20, 10);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Owner.Id, Is.EqualTo(10));
            Assert.That(result.Assets.Single(asset => !asset.IsDeleted).Material!.MaterialName, Is.EqualTo("Steel"));
            Assert.That(result.Assets.Single(asset => !asset.IsDeleted).CurrentRevision!.FilePath, Is.EqualTo("/models/alpha.step"));
            Assert.That(context.ChangeTracker.Entries<Project>(), Is.Empty);
            Assert.That(await repository.GetProjectDetailsByIdAndUserAsNoTrackingAsync(20, 11), Is.Null);
        }

        private static async Task<AssetLibraryDbContext> CreateSeededContextAsync()
        {
            AssetLibraryDbContext context = new(
                new DbContextOptionsBuilder<AssetLibraryDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options);
            User owner = CreateUser(10, "owner");
            User otherOwner = CreateUser(11, "other");
            Project zulu = CreateProject(20, "Zulu", owner, false);
            Project alpha = CreateProject(21, "Alpha", owner, false);
            Project deleted = CreateProject(22, "Deleted", owner, true);
            Project other = CreateProject(23, "Other", otherOwner, false);
            Material material = new() { MaterialId = 30, MaterialName = "Steel" };
            AddAssetWithRevision(zulu, owner, material, 40, 50, "/models/alpha.step", false);
            AddAssetWithRevision(alpha, owner, material, 43, 53, "/models/other.step", false);
            AddAssetWithRevision(deleted, owner, material, 41, 51, "/models/deleted.step", false);
            AddAssetWithRevision(zulu, owner, material, 42, 52, "/models/hidden.step", true);
            context.AddRange(owner, otherOwner, material, zulu, alpha, deleted, other);
            await context.SaveChangesAsync();
            return context;
        }

        private static User CreateUser(int id, string name) => new()
        {
            Id = id,
            UserName = name,
            FirstName = "Ada",
            LastName = "Lovelace",
            DateOfBirth = new DateTime(1990, 1, 1),
            City = "London",
            Country = "UK"
        };

        private static Project CreateProject(int id, string name, User owner, bool isDeleted) => new()
        {
            ProjectId = id,
            ProjectName = name,
            OwnerId = owner.Id,
            Owner = owner,
            CreatedOn = DateTime.UtcNow,
            IsDeleted = isDeleted,
            Status = Status.Draft
        };

        private static void AddAssetWithRevision(Project project, User owner, Material material, int assetId, int revisionId, string path, bool isDeleted)
        {
            Asset asset = new()
            {
                AssetId = assetId,
                ProjectId = project.ProjectId,
                Project = project,
                OwnerId = owner.Id,
                Owner = owner,
                MaterialId = material.MaterialId,
                Material = material,
                AssetName = $"Asset {assetId}",
                Status = Status.Draft,
                CreatedOn = DateTime.UtcNow,
                IsDeleted = isDeleted
            };
            Revision revision = new()
            {
                RevisionId = revisionId,
                AssetId = assetId,
                Asset = asset,
                FilePath = path,
                FileExtension = ".step",
                FileSizeBytes = 20,
                OriginalFileName = $"{assetId}.step",
                RevisionNumber = 1,
                UploadedByUserId = owner.Id,
                UploadedByUser = owner,
                UploadedOn = DateTime.UtcNow
            };
            asset.Revisions.Add(revision);
            asset.CurrentRevision = revision;
            asset.CurrentRevisionId = revisionId;
            project.Assets.Add(asset);
        }
    }
}
