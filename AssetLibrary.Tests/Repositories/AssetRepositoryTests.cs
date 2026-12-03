using AssetLibrary.Data;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Tests.Repositories
{
    [TestFixture]
    public class AssetRepositoryTests
    {
        [Test]
        public async Task GetDetailsForUserAsNoTrackingAsync_ReturnsOwnedActiveAssetWithDetailsWithoutTracking()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, Project project, Material material, Asset asset, Revision revision) = await SeedAssetGraphAsync(context, isDeleted: false);
            Revision olderRevision = CreateRevision(asset, owner, 2);
            olderRevision.RevisionId = 99;
            context.Revisions.Add(olderRevision);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();
            AssetRepository repository = new(context);

            Asset? result = await repository.GetDetailsForUserAsNoTrackingAsync(asset.AssetId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Project.ProjectId, Is.EqualTo(project.ProjectId));
            Assert.That(result.Material!.MaterialId, Is.EqualTo(material.MaterialId));
            Assert.That(result.Owner.Id, Is.EqualTo(owner.Id));
            Assert.That(result.CurrentRevision!.RevisionId, Is.EqualTo(revision.RevisionId));
            Assert.That(result.Revisions, Has.Count.EqualTo(2));
            Assert.That(result.Revisions.Single(r => r.RevisionId == revision.RevisionId).UploadedByUser.Id, Is.EqualTo(11));
            Assert.That(context.ChangeTracker.Entries<Asset>(), Is.Empty);
        }

        [TestCase(true, true, false)]
        [TestCase(false, false, false)]
        [TestCase(false, true, true)]
        public async Task GetForUserAsNoTrackingAsync_RequiresOwnerAndActiveAsset(bool isDeleted, bool sameOwner, bool expected)
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, _, Asset asset, _) = await SeedAssetGraphAsync(context, isDeleted);
            context.ChangeTracker.Clear();
            AssetRepository repository = new(context);
            int userId = sameOwner ? owner.Id : owner.Id + 1;

            Asset? result = await repository.GetForUserAsNoTrackingAsync(asset.AssetId, userId);

            Assert.That(result is not null, Is.EqualTo(expected));
            Assert.That(context.ChangeTracker.Entries<Asset>(), Is.Empty);
        }

        [Test]
        public async Task GetForUserWithProjectsAndCurrentRevisionAsNoTrackingAsync_LoadsProjectAndCurrentRevision()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, Project project, _, Asset asset, Revision revision) = await SeedAssetGraphAsync(context, false);
            context.ChangeTracker.Clear();
            AssetRepository repository = new(context);

            Asset? result = await repository.GetForUserWithProjectsAndCurrentRevisionAsNoTrackingAsync(asset.AssetId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Project.ProjectId, Is.EqualTo(project.ProjectId));
            Assert.That(result.CurrentRevision!.RevisionId, Is.EqualTo(revision.RevisionId));
            Assert.That(context.ChangeTracker.Entries<Asset>(), Is.Empty);
        }

        [Test]
        public async Task GetForDeleteViewModelAsync_LoadsProjectAndCurrentRevisionForActiveOwnerAsset()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, Project project, _, Asset asset, Revision revision) = await SeedAssetGraphAsync(context, false);
            context.ChangeTracker.Clear();
            AssetRepository repository = new(context);

            Asset? result = await repository.GetForDeleteViewModelAsync(asset.AssetId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Project.ProjectId, Is.EqualTo(project.ProjectId));
            Assert.That(result.CurrentRevision!.RevisionId, Is.EqualTo(revision.RevisionId));
            Assert.That(context.Entry(result).State, Is.EqualTo(EntityState.Unchanged));
        }

        [Test]
        public async Task GetForUserAsync_ReturnsTrackedActiveAssetForOwner()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, _, Asset asset, _) = await SeedAssetGraphAsync(context, false);
            context.ChangeTracker.Clear();
            AssetRepository repository = new(context);

            Asset? result = await repository.GetForUserAsync(asset.AssetId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(context.Entry(result!).State, Is.EqualTo(EntityState.Unchanged));
        }

        [Test]
        public async Task GetWithRevisionsForUserAsync_LoadsRevisionsForActiveOwnerAsset()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, _, Asset asset, _) = await SeedAssetGraphAsync(context, false);
            context.ChangeTracker.Clear();
            AssetRepository repository = new(context);

            Asset? result = await repository.GetWithRevisionsForUserAsync(asset.AssetId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Revisions, Has.Count.EqualTo(1));
            Assert.That(context.Entry(result).State, Is.EqualTo(EntityState.Unchanged));
        }

        [Test]
        public async Task GetDeletedWithRevisionsForUserAsync_LoadsRevisionsOnlyForDeletedOwnerAsset()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, _, Asset asset, _) = await SeedAssetGraphAsync(context, true);
            context.ChangeTracker.Clear();
            AssetRepository repository = new(context);

            Asset? result = await repository.GetDeletedWithRevisionsForUserAsync(asset.AssetId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Revisions, Has.Count.EqualTo(1));
            Assert.That(result.IsDeleted, Is.True);
        }

        private static async Task<(User Owner, Project Project, Material Material, Asset Asset, Revision Revision)> SeedAssetGraphAsync(AssetLibraryDbContext context, bool isDeleted)
        {
            User owner = new() { Id = 10, UserName = "owner", FirstName = "Ada", LastName = "Lovelace", DateOfBirth = new DateTime(1990, 1, 1), City = "London", Country = "UK" };
            User uploader = new() { Id = 11, UserName = "uploader", FirstName = "Grace", LastName = "Hopper", DateOfBirth = new DateTime(1990, 1, 1), City = "Arlington", Country = "US" };
            Project project = new() { ProjectId = 20, ProjectName = "Project", OwnerId = owner.Id, Owner = owner, CreatedOn = DateTime.UtcNow, IsDeleted = false, Status = Status.Draft };
            Material material = new() { MaterialId = 30, MaterialName = "Steel" };
            Asset asset = new() { AssetId = 40, ProjectId = project.ProjectId, Project = project, OwnerId = owner.Id, Owner = owner, MaterialId = material.MaterialId, Material = material, AssetName = "Gear", Status = Status.Draft, CreatedOn = DateTime.UtcNow, IsDeleted = isDeleted };
            Revision revision = CreateRevision(asset, uploader, 1);
            revision.RevisionId = 50;
            asset.Revisions.Add(revision);
            asset.CurrentRevision = revision;
            asset.CurrentRevisionId = revision.RevisionId;
            context.AddRange(owner, uploader, project, material, asset, revision);
            await context.SaveChangesAsync();
            return (owner, project, material, asset, revision);
        }

        private static Revision CreateRevision(Asset asset, User uploader, int number) => new()
        {
            AssetId = asset.AssetId,
            Asset = asset,
            FilePath = $"/uploads/{number}.step",
            FileExtension = ".step",
            FileSizeBytes = 10,
            OriginalFileName = $"{number}.step",
            RevisionNumber = number,
            UploadedByUserId = uploader.Id,
            UploadedByUser = uploader,
            UploadedOn = DateTime.UtcNow
        };

        private static AssetLibraryDbContext CreateContext() => new(
            new DbContextOptionsBuilder<AssetLibraryDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
    }
}
