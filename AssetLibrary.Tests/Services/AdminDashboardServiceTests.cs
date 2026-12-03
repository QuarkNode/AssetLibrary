using AssetLibrary.Data.Common;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Services.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MockQueryable;
using MockQueryable.Moq;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class AdminDashboardServiceTests
    {
        [Test]
        public async Task GeTotalUsersAsync_ReturnsTotalActiveDeletedAndAdministratorCounts()
        {
            List<User> users = new()
            {
                CreateUser(1, isDeleted: false),
                CreateUser(2, isDeleted: false),
                CreateUser(3, isDeleted: true)
            };
            Mock<UserManager<User>> userManagerMock = CreateUserManagerMock();
            userManagerMock.Setup(manager => manager.Users).Returns(users.BuildMock());
            userManagerMock.Setup(manager => manager.GetUsersInRoleAsync(CommonApplicationConstants.AdminRole))
                .ReturnsAsync(new List<User> { users[0] });
            AdminDashboardService service = new(userManagerMock.Object);

            var result = await service.GeTotalUsersAsync();

            Assert.Multiple(() =>
            {
                Assert.That(result.TotalUsers, Is.EqualTo(3));
                Assert.That(result.ActiveUsers, Is.EqualTo(2));
                Assert.That(result.DeletedUsers, Is.EqualTo(1));
                Assert.That(result.Administrators, Is.EqualTo(1));
            });
            userManagerMock.Verify(manager => manager.GetUsersInRoleAsync(CommonApplicationConstants.AdminRole), Times.Once);
        }

        private static User CreateUser(int id, bool isDeleted) => new()
        {
            Id = id,
            UserName = $"user{id}",
            FirstName = $"First{id}",
            LastName = $"Last{id}",
            City = "City",
            Country = "Country",
            DateOfBirth = new DateTime(1990, 1, 1),
            Gender = Gender.Female,
            CreatedOn = DateTime.UtcNow,
            IsDeleted = isDeleted
        };

        private static Mock<UserManager<User>> CreateUserManagerMock()
        {
            Mock<IUserStore<User>> storeMock = new();
            return new Mock<UserManager<User>>(
                storeMock.Object,
                Options.Create(new IdentityOptions()),
                new PasswordHasher<User>(),
                Array.Empty<IUserValidator<User>>(),
                Array.Empty<IPasswordValidator<User>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                new ServiceCollection().BuildServiceProvider(),
                Mock.Of<ILogger<UserManager<User>>>());
        }
    }
}
