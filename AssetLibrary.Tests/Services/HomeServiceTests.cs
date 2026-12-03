using AssetLibrary.Data.Models;
using AssetLibrary.Data.Repositories.Contracts;
using AssetLibrary.Services.Services;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class HomeServiceTests
    {
        private Mock<IProjectRepository> projectRepositoryMock = null!;
        private HomeService service = null!;

        [SetUp]
        public void SetUp()
        {
            projectRepositoryMock = new Mock<IProjectRepository>();
            service = new HomeService(projectRepositoryMock.Object);
        }

        [Test]
        public async Task GetHomeViewModelAsync_AnonymousUserGetsDefaultsWithoutRepositoryAccess()
        {
            var result = await service.GetHomeViewModelAsync(null);

            Assert.That(result, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(result.IsLoggedIn, Is.False);
                Assert.That(result.Projects, Is.Empty);
                Assert.That(result.ProjectCount, Is.Zero);
            });
            projectRepositoryMock.Verify(
                repository => repository.GetByUserIdAndOrderedByNameAsNoTrackingAsync(It.IsAny<int>()),
                Times.Never);
        }

        [Test]
        public async Task GetHomeViewModelAsync_MapsProjectsInRepositoryOrderAndCountsActiveAssets()
        {
            const int userId = 42;
            Project firstProject = CreateProject(10, "First", "thumbs/first.png");
            firstProject.Assets = new List<Asset>
            {
                new() { AssetId = 1, IsDeleted = false },
                new() { AssetId = 2, IsDeleted = true },
                new() { AssetId = 3, IsDeleted = false }
            };
            Project secondProject = CreateProject(20, "Second", null);
            secondProject.Assets = null!;
            Project thirdProject = CreateProject(30, "Third", "thumbs/third.png");
            thirdProject.Assets = new List<Asset>();

            projectRepositoryMock
                .Setup(repository => repository.GetByUserIdAndOrderedByNameAsNoTrackingAsync(userId))
                .ReturnsAsync(new List<Project> { firstProject, secondProject, thirdProject });

            var result = await service.GetHomeViewModelAsync(userId);

            Assert.That(result.IsLoggedIn, Is.True);
            Assert.That(result.Projects.Select(project =>
                (project.ProjectId, project.ProjectName, project.AssetCount, project.ThumbnailUrl)),
                Is.EqualTo(new[]
                {
                    (10, "First", 2, "thumbs/first.png"),
                    (20, "Second", 0, (string?)null),
                    (30, "Third", 0, "thumbs/third.png")
                }));
            Assert.That(result.ProjectCount, Is.EqualTo(3));
            projectRepositoryMock.Verify(
                repository => repository.GetByUserIdAndOrderedByNameAsNoTrackingAsync(userId),
                Times.Once);
        }

        [Test]
        public async Task GetHomeViewModelAsync_AuthenticatedUserWithNoProjectsHasZeroProjectCount()
        {
            const int userId = 42;
            projectRepositoryMock
                .Setup(repository => repository.GetByUserIdAndOrderedByNameAsNoTrackingAsync(userId))
                .ReturnsAsync(new List<Project>());

            var result = await service.GetHomeViewModelAsync(userId);

            Assert.That(result.IsLoggedIn, Is.True);
            Assert.That(result.Projects, Is.Empty);
            Assert.That(result.ProjectCount, Is.Zero);
        }

        private static Project CreateProject(int id, string name, string? thumbnailPath) => new()
        {
            ProjectId = id,
            OwnerId = 42,
            ProjectName = name,
            ThumbnailPath = thumbnailPath,
            CreatedOn = DateTime.UtcNow,
            Assets = new List<Asset>()
        };
    }
}
