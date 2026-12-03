using AssetLibrary.Data.Common;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Services.Models.Admin;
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
    public class AdminUserServiceTests
    {
        private Mock<UserManager<User>> userManagerMock = null!;
        private AdminUserService service = null!;

        [SetUp]
        public void SetUp()
        {
            userManagerMock = CreateUserManagerMock();
            service = new AdminUserService(userManagerMock.Object);
        }

        [Test]
        public async Task GetAllUsersAsync_FiltersSearchRoleAndStatusAndMapsRole()
        {
            List<User> users = new()
            {
                CreateUser(2, "target", "second@example.com", "Other", "Person", isDeleted: true),
                CreateUser(1, "AdminName", "admin@example.com", "Target", "Person", isDeleted: false),
                CreateUser(3, "target-three", "third@example.com", "Third", "Person", isDeleted: false)
            };
            SetupUsers(users);
            userManagerMock.Setup(manager => manager.GetRolesAsync(It.IsAny<User>()))
                .Returns<User>(user => Task.FromResult<IList<string>>(
                    user.Id == 1 ? new List<string> { CommonApplicationConstants.AdminRole } : new List<string> { CommonApplicationConstants.UserRole }));

            var result = await service.GetAllUsersAsync(
                searchTerm: "  target ",
                roleFilter: "administrator",
                statusFilter: "ACTIVE",
                page: 1,
                pageSize: 10);

            Assert.That(result.TotalItems, Is.EqualTo(1));
            Assert.That(result.Items.Count(), Is.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(result.Items.Single().Id, Is.EqualTo(1));
                Assert.That(result.Items.Single().Username, Is.EqualTo("AdminName"));
                Assert.That(result.Items.Single().Email, Is.EqualTo("admin@example.com"));
                Assert.That(result.Items.Single().Role, Is.EqualTo(CommonApplicationConstants.AdminRole));
                Assert.That(result.Items.Single().IsDeleted, Is.False);
            });
        }

        [Test]
        public async Task GetAllUsersAsync_SortsUsersAndNormalizesPageAndPageSize()
        {
            List<User> users = new()
            {
                CreateUser(3, "three", "3@example.com", "Three", "User"),
                CreateUser(1, "one", "1@example.com", "One", "User"),
                CreateUser(2, "two", "2@example.com", "Two", "User")
            };
            SetupUsers(users);
            userManagerMock.Setup(manager => manager.GetRolesAsync(It.IsAny<User>())).ReturnsAsync(new List<string>());

            var result = await service.GetAllUsersAsync(page: 0, pageSize: 500);

            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.PageSize, Is.EqualTo(100));
            Assert.That(result.TotalItems, Is.EqualTo(3));
            Assert.That(result.Items.Select(item => item.Id), Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(result.Items.All(item => item.Role == CommonApplicationConstants.UserRole), Is.True);
        }

        [Test]
        public async Task GetAllUsersAsync_ReportsFilteredTotalAndReturnsRequestedPage()
        {
            List<User> users = Enumerable.Range(1, 5)
                .Select(id => CreateUser(id, $"user{id}", $"{id}@example.com", "First", "Last"))
                .ToList();
            SetupUsers(users);
            userManagerMock.Setup(manager => manager.GetRolesAsync(It.IsAny<User>())).ReturnsAsync(new List<string>());

            var result = await service.GetAllUsersAsync(page: 2, pageSize: 2);

            Assert.That(result.TotalItems, Is.EqualTo(5));
            Assert.That(result.CurrentPage, Is.EqualTo(2));
            Assert.That(result.PageSize, Is.EqualTo(2));
            Assert.That(result.Items.Select(item => item.Id), Is.EqualTo(new[] { 3, 4 }));
        }

        [Test]
        public async Task GetAllUsersAsync_MapsNullUsernameAndEmailAsEmptyStrings()
        {
            User user = CreateUser(1, null, null, "First", "Last");
            SetupUsers(new List<User> { user });
            userManagerMock.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(new List<string>());

            var result = await service.GetAllUsersAsync();

            Assert.That(result.Items.Single().Username, Is.Empty);
            Assert.That(result.Items.Single().Email, Is.Empty);
        }

        [Test]
        public async Task GetUserDetailsAsync_ReturnsNullWhenUserIsMissing()
        {
            userManagerMock.Setup(manager => manager.FindByIdAsync("4")).ReturnsAsync((User?)null);

            Assert.That(await service.GetUserDetailsAsync(4), Is.Null);
            userManagerMock.Verify(manager => manager.GetRolesAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public async Task GetUserDetailsAsync_MapsUserAndAdministratorRole()
        {
            User user = CreateUser(4, "admin", "admin@example.com", "Ada", "Lovelace", isDeleted: true);
            user.DeletedOn = DateTime.UtcNow.AddDays(-1);
            user.DateOfBirth = new DateTime(1980, 12, 10);
            user.Gender = Gender.Female;
            userManagerMock.Setup(manager => manager.FindByIdAsync("4")).ReturnsAsync(user);
            userManagerMock.Setup(manager => manager.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { CommonApplicationConstants.AdminRole });

            AdminUserDetailsViewModel? result = await service.GetUserDetailsAsync(4);

            Assert.Multiple(() =>
            {
                Assert.That(result!.Id, Is.EqualTo(4));
                Assert.That(result.Username, Is.EqualTo("admin"));
                Assert.That(result.Email, Is.EqualTo("admin@example.com"));
                Assert.That(result.FirstName, Is.EqualTo("Ada"));
                Assert.That(result.LastName, Is.EqualTo("Lovelace"));
                Assert.That(result.Role, Is.EqualTo(CommonApplicationConstants.AdminRole));
                Assert.That(result.IsDeleted, Is.True);
                Assert.That(result.DeletedOn, Is.EqualTo(user.DeletedOn));
                Assert.That(result.DateOfBirth, Is.EqualTo(user.DateOfBirth));
                Assert.That(result.City, Is.EqualTo(user.City));
                Assert.That(result.Country, Is.EqualTo(user.Country));
                Assert.That(result.Gender, Is.EqualTo(user.Gender));
            });
        }

        [Test]
        public async Task GetUserForEditAsync_ReturnsNullForMissingOrDeletedUser()
        {
            User deletedUser = CreateUser(4, "deleted", "deleted@example.com", "Deleted", "User", isDeleted: true);
            userManagerMock.Setup(manager => manager.FindByIdAsync("1")).ReturnsAsync((User?)null);
            userManagerMock.Setup(manager => manager.FindByIdAsync("4")).ReturnsAsync(deletedUser);

            Assert.That(await service.GetUserForEditAsync(1), Is.Null);
            Assert.That(await service.GetUserForEditAsync(4), Is.Null);
            userManagerMock.Verify(manager => manager.GetRolesAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public async Task GetUserForEditAsync_MapsActiveUserFieldsAndUserRoleFallback()
        {
            User user = CreateUser(4, "user", "user@example.com", "First", "Last");
            userManagerMock.Setup(manager => manager.FindByIdAsync("4")).ReturnsAsync(user);
            userManagerMock.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(new List<string>());

            EditAdminUserViewModel? result = await service.GetUserForEditAsync(4);

            Assert.Multiple(() =>
            {
                Assert.That(result!.Id, Is.EqualTo(4));
                Assert.That(result.Username, Is.EqualTo("user"));
                Assert.That(result.Email, Is.EqualTo("user@example.com"));
                Assert.That(result.FirstName, Is.EqualTo("First"));
                Assert.That(result.LastName, Is.EqualTo("Last"));
                Assert.That(result.City, Is.EqualTo(user.City));
                Assert.That(result.Country, Is.EqualTo(user.Country));
                Assert.That(result.Role, Is.EqualTo(CommonApplicationConstants.UserRole));
            });
        }

        [Test]
        public async Task UpdateUserAsync_ReturnsFalseForMissingDeletedOrInvalidRole()
        {
            User deletedUser = CreateUser(2, "deleted", "deleted@example.com", "Deleted", "User", isDeleted: true);
            userManagerMock.Setup(manager => manager.FindByIdAsync("1")).ReturnsAsync((User?)null);
            userManagerMock.Setup(manager => manager.FindByIdAsync("2")).ReturnsAsync(deletedUser);
            userManagerMock.Setup(manager => manager.FindByIdAsync("3")).ReturnsAsync(CreateUser(3, "user", "user@example.com", "User", "Name"));

            Assert.That(await service.UpdateUserAsync(CreateEditModel(1, CommonApplicationConstants.UserRole)), Is.False);
            Assert.That(await service.UpdateUserAsync(CreateEditModel(2, CommonApplicationConstants.UserRole)), Is.False);
            Assert.That(await service.UpdateUserAsync(CreateEditModel(3, "Invalid")), Is.False);
            userManagerMock.Verify(manager => manager.UpdateAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public async Task UpdateUserAsync_ReturnsFalseWhenIdentityProfileUpdateFails()
        {
            User user = CreateUser(3, "old", "old@example.com", "Old", "User");
            userManagerMock.Setup(manager => manager.FindByIdAsync("3")).ReturnsAsync(user);
            userManagerMock.Setup(manager => manager.UpdateAsync(user)).ReturnsAsync(IdentityResult.Failed());

            Assert.That(await service.UpdateUserAsync(CreateEditModel(3, CommonApplicationConstants.UserRole)), Is.False);
            userManagerMock.Verify(manager => manager.GetRolesAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public async Task UpdateUserAsync_UpdatesUserAndRetainsNullOptionalValuesAndExistingRole()
        {
            User user = CreateUser(3, "old", "old@example.com", "Old", "User");
            DateTime originalBirthDate = user.DateOfBirth;
            Gender originalGender = user.Gender;
            EditAdminUserViewModel model = CreateEditModel(3, CommonApplicationConstants.UserRole);
            model.DateOfBirth = null;
            model.Gender = null;
            model.City = null;
            model.Country = null;
            userManagerMock.Setup(manager => manager.FindByIdAsync("3")).ReturnsAsync(user);
            userManagerMock.Setup(manager => manager.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.GetRolesAsync(user))
                .ReturnsAsync(new List<string> { CommonApplicationConstants.UserRole });

            bool result = await service.UpdateUserAsync(model);

            Assert.That(result, Is.True);
            Assert.Multiple(() =>
            {
                Assert.That(user.UserName, Is.EqualTo(model.Username));
                Assert.That(user.Email, Is.EqualTo(model.Email));
                Assert.That(user.FirstName, Is.EqualTo(model.FirstName));
                Assert.That(user.LastName, Is.EqualTo(model.LastName));
                Assert.That(user.DateOfBirth, Is.EqualTo(originalBirthDate));
                Assert.That(user.Gender, Is.EqualTo(originalGender));
                Assert.That(user.City, Is.Empty);
                Assert.That(user.Country, Is.Empty);
            });
            userManagerMock.Verify(manager => manager.AddToRoleAsync(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
            userManagerMock.Verify(manager => manager.RemoveFromRolesAsync(It.IsAny<User>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        }

        [Test]
        public async Task UpdateUserAsync_AddsRequestedRoleThenRemovesPreviousRoles()
        {
            User user = CreateUser(3, "old", "old@example.com", "Old", "User");
            IList<string> roles = new List<string> { CommonApplicationConstants.UserRole };
            EditAdminUserViewModel model = CreateEditModel(3, CommonApplicationConstants.AdminRole);
            userManagerMock.Setup(manager => manager.FindByIdAsync("3")).ReturnsAsync(user);
            userManagerMock.Setup(manager => manager.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(roles);
            userManagerMock.Setup(manager => manager.AddToRoleAsync(user, CommonApplicationConstants.AdminRole)).ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.RemoveFromRolesAsync(user, roles)).ReturnsAsync(IdentityResult.Success);

            bool result = await service.UpdateUserAsync(model);

            Assert.That(result, Is.True);
            userManagerMock.Verify(manager => manager.AddToRoleAsync(user, CommonApplicationConstants.AdminRole), Times.Once);
            userManagerMock.Verify(manager => manager.RemoveFromRolesAsync(user, roles), Times.Once);
        }

        [Test]
        public async Task UpdateUserAsync_ReturnsFalseWhenRoleAddFailsWithoutRemovingExistingRoles()
        {
            User user = CreateUser(3, "old", "old@example.com", "Old", "User");
            IList<string> roles = new List<string> { CommonApplicationConstants.UserRole };
            userManagerMock.Setup(manager => manager.FindByIdAsync("3")).ReturnsAsync(user);
            userManagerMock.Setup(manager => manager.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(roles);
            userManagerMock.Setup(manager => manager.AddToRoleAsync(user, CommonApplicationConstants.AdminRole)).ReturnsAsync(IdentityResult.Failed());

            Assert.That(await service.UpdateUserAsync(CreateEditModel(3, CommonApplicationConstants.AdminRole)), Is.False);
            userManagerMock.Verify(manager => manager.RemoveFromRolesAsync(It.IsAny<User>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        }

        [Test]
        public async Task UpdateUserAsync_ReturnsFalseWhenRemovingOldRolesFails()
        {
            User user = CreateUser(3, "old", "old@example.com", "Old", "User");
            IList<string> roles = new List<string> { CommonApplicationConstants.UserRole };
            userManagerMock.Setup(manager => manager.FindByIdAsync("3")).ReturnsAsync(user);
            userManagerMock.Setup(manager => manager.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.GetRolesAsync(user)).ReturnsAsync(roles);
            userManagerMock.Setup(manager => manager.AddToRoleAsync(user, CommonApplicationConstants.AdminRole)).ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.RemoveFromRolesAsync(user, roles)).ReturnsAsync(IdentityResult.Failed());

            Assert.That(await service.UpdateUserAsync(CreateEditModel(3, CommonApplicationConstants.AdminRole)), Is.False);
        }

        private void SetupUsers(List<User> users) => userManagerMock.Setup(manager => manager.Users).Returns(users.BuildMock());

        private static User CreateUser(int id, string? username, string? email, string firstName, string lastName, bool isDeleted = false) => new()
        {
            Id = id,
            UserName = username,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            City = "City",
            Country = "Country",
            DateOfBirth = new DateTime(1990, 1, 1),
            Gender = Gender.Female,
            CreatedOn = DateTime.UtcNow,
            IsDeleted = isDeleted
        };

        private static EditAdminUserViewModel CreateEditModel(int id, string role) => new()
        {
            Id = id,
            Username = "updated",
            Email = "updated@example.com",
            FirstName = "Updated",
            LastName = "User",
            City = "Updated city",
            Country = "Updated country",
            Role = role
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
