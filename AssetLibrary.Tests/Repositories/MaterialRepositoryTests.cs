using AssetLibrary.Data;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AssetLibrary.Tests.Repositories
{
    [TestFixture]
    public class MaterialRepositoryTests
    {
        [Test]
        public async Task GetAllAsync_ReturnsEveryMaterialWithoutTracking()
        {
            await using AssetLibraryDbContext context = CreateContext();
            context.Materials.AddRange(
                new Material { MaterialId = 1, MaterialName = "Aluminum" },
                new Material { MaterialId = 2, MaterialName = "Steel" });
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();
            MaterialRepository repository = new(context);

            List<Material> result = await repository.GetAllAsync();

            Assert.That(result.Select(material => material.MaterialName), Is.EquivalentTo(new[] { "Aluminum", "Steel" }));
            Assert.That(context.ChangeTracker.Entries<Material>(), Is.Empty);
        }

        [Test]
        public async Task GetAllAsync_WhenNoMaterialsExist_ReturnsEmptyList()
        {
            await using AssetLibraryDbContext context = CreateContext();
            MaterialRepository repository = new(context);

            List<Material> result = await repository.GetAllAsync();

            Assert.That(result, Is.Empty);
        }

        private static AssetLibraryDbContext CreateContext() => new(
            new DbContextOptionsBuilder<AssetLibraryDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);
    }
}
