using AssetLibrary.Data;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Tests.Repositories
{
    [TestFixture]
    public class RevisionRepositoryTests
    {
        [Test]
        public async Task GetCurrentForAssetUserAsNoTrackingAsync_ReturnsCurrentRevisionOfOwnedActiveAsset()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, Asset asset, Revision current, _) = await SeedRevisionGraphAsync(context, false, false);
            context.ChangeTracker.Clear();
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetCurrentForAssetUserAsNoTrackingAsync(asset.AssetId, owner.Id);

            Assert.That(result!.RevisionId, Is.EqualTo(current.RevisionId));
            Assert.That(context.ChangeTracker.Entries<Revision>(), Is.Empty);
        }

        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public async Task GetCurrentForAssetUserAsNoTrackingAsync_RejectsDeletedOrWrongOwner(bool assetDeleted, bool wrongOwner, bool expected)
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, Asset asset, _, _) = await SeedRevisionGraphAsync(context, assetDeleted, false);
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetCurrentForAssetUserAsNoTrackingAsync(asset.AssetId, wrongOwner ? owner.Id + 1 : owner.Id);

            Assert.That(result is not null, Is.EqualTo(expected));
        }

        [Test]
        public async Task GetCurrentRevisionForDeletedAssetAsync_RequiresDeletedAssetAndDeletedOwnedProject()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, Asset asset, Revision current, _) = await SeedRevisionGraphAsync(context, true, true);
            context.ChangeTracker.Clear();
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetCurrentRevisionForDeletedAssetAsync(asset.AssetId, owner.Id);

            Assert.That(result!.RevisionId, Is.EqualTo(current.RevisionId));
            Assert.That(context.ChangeTracker.Entries<Revision>(), Is.Empty);
        }

        [TestCase(false, true, false)]
        [TestCase(true, false, false)]
        [TestCase(true, true, true)]
        public async Task GetCurrentRevisionForDeletedAssetAsync_RejectsWrongDeletionStateOrOwner(bool assetDeleted, bool projectDeleted, bool expected)
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, Asset asset, _, _) = await SeedRevisionGraphAsync(context, assetDeleted, projectDeleted);
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetCurrentRevisionForDeletedAssetAsync(asset.AssetId, owner.Id);

            Assert.That(result is not null, Is.EqualTo(expected));
        }

        [Test]
        public async Task GetForDeletedAssetByUserAsync_ReturnsRevisionForDeletedAssetAndDeletedProject()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, _, Revision current, _) = await SeedRevisionGraphAsync(context, true, true);
            context.ChangeTracker.Clear();
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetForDeletedAssetByUserAsync(current.RevisionId, owner.Id);

            Assert.That(result!.RevisionId, Is.EqualTo(current.RevisionId));
            Assert.That(context.ChangeTracker.Entries<Revision>(), Is.Empty);
        }

        [Test]
        public async Task GetForThumbnailUpdateAsync_ReturnsTrackedRevision()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (_, _, _, Revision current, _) = await SeedRevisionGraphAsync(context, false, false);
            context.ChangeTracker.Clear();
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetForThumbnailUpdateAsync(current.RevisionId);

            Assert.That(result, Is.Not.Null);
            Assert.That(context.Entry(result!).State, Is.EqualTo(EntityState.Unchanged));
            Assert.That(await repository.GetForThumbnailUpdateAsync(-1), Is.Null);
        }

        [Test]
        public async Task GetForUserAsNoTrackingAsync_RequiresActiveOwnedAsset()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, _, Revision current, _) = await SeedRevisionGraphAsync(context, false, false);
            context.ChangeTracker.Clear();
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetForUserAsNoTrackingAsync(current.RevisionId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(context.ChangeTracker.Entries<Revision>(), Is.Empty);
            Assert.That(await repository.GetForUserAsNoTrackingAsync(current.RevisionId, owner.Id + 1), Is.Null);
        }

        [Test]
        public async Task GetForUserWithAssetAsync_IncludesAssetAndTracksResult()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (User owner, _, Asset asset, Revision current, _) = await SeedRevisionGraphAsync(context, false, false);
            context.ChangeTracker.Clear();
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetForUserWithAssetAsync(current.RevisionId, owner.Id);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Asset.AssetId, Is.EqualTo(asset.AssetId));
            Assert.That(context.Entry(result).State, Is.EqualTo(EntityState.Unchanged));
            Assert.That(await repository.GetForUserWithAssetAsync(current.RevisionId, owner.Id + 1), Is.Null);
        }

        [Test]
        public async Task GetNextRevisionNumberAsync_ReturnsMaximumOrNullWhenNoRevisions()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (_, _, Asset asset, _, _) = await SeedRevisionGraphAsync(context, false, false);
            context.ChangeTracker.Clear();
            Revision second = new()
            {
                RevisionId = 51,
                AssetId = asset.AssetId,
                FilePath = "/uploads/5.step",
                FileExtension = ".step",
                FileSizeBytes = 10,
                OriginalFileName = "5.step",
                RevisionNumber = 5,
                UploadedByUserId = 11,
                UploadedOn = DateTime.UtcNow
            };
            context.Revisions.Add(second);
            await context.SaveChangesAsync();
            RevisionRepository repository = new(context);

            Assert.That(await repository.GetNextRevisionNumberAsync(asset.AssetId), Is.EqualTo(5));
            Assert.That(await repository.GetNextRevisionNumberAsync(-1), Is.Null);
        }

        [Test]
        public async Task GetPreviousForAssetAsync_ReturnsHighestNumberExceptExcludedRevision()
        {
            await using AssetLibraryDbContext context = CreateContext();
            (_, _, Asset asset, Revision current, Revision older) = await SeedRevisionGraphAsync(context, false, false);
            Revision newest = CreateRevision(asset, older.UploadedByUser, 3);
            newest.RevisionId = 52;
            context.Revisions.Add(newest);
            await context.SaveChangesAsync();
            RevisionRepository repository = new(context);

            Revision? result = await repository.GetPreviousForAssetAsync(asset.AssetId, current.RevisionId);

            Assert.That(result!.RevisionId, Is.EqualTo(newest.RevisionId));
            Assert.That(await repository.GetPreviousForAssetAsync(-1, current.RevisionId), Is.Null);
        }

        private static async Task<(User Owner, Project Project, Asset Asset, Revision Current, Revision Older)> SeedRevisionGraphAsync(AssetLibraryDbContext context, bool assetDeleted, bool projectDeleted)
        {
            User owner = new()
            {
                Id = 10,
                UserName = "owner",
                FirstName = "Ada",
                LastName = "Lovelace",
                DateOfBirth = new DateTime(1990, 1, 1),
                City = "London",
                Country = "UK"
            };
            User uploader = new()
            {
                Id = 11,
                UserName = "uploader",
                FirstName = "Grace",
                LastName = "Hopper",
                DateOfBirth = new DateTime(1990, 1, 1),
                City = "Arlington",
                Country = "US"
            };
            Project project = new()
            {
                ProjectId = 20,
                ProjectName = "Project",
                OwnerId = owner.Id,
                Owner = owner,
                CreatedOn = DateTime.UtcNow,
                IsDeleted = projectDeleted,
                Status = Status.Draft
            };
            Asset asset = new()
            {
                AssetId = 40,
                ProjectId = project.ProjectId,
                Project = project,
                OwnerId = owner.Id,
                Owner = owner,
                AssetName = "Gear",
                Status = Status.Draft,
                CreatedOn = DateTime.UtcNow,
                IsDeleted = assetDeleted
            };

            Revision older = CreateRevision(asset, uploader, 1);

            older.RevisionId = 49;

            Revision current = CreateRevision(asset, uploader, 2);

            current.RevisionId = 50;

            asset.Revisions.Add(older);
            asset.Revisions.Add(current);

            asset.CurrentRevision = current;
            asset.CurrentRevisionId = current.RevisionId;

            context.AddRange(owner, uploader, project, asset, older, current);

            await context.SaveChangesAsync();

            return (owner, project, asset, current, older);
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
