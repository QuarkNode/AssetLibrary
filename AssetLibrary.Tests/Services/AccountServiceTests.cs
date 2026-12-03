using AssetLibrary.Data.Common;
using AssetLibrary.Data.Models;
using AssetLibrary.Data.Models.Enum;
using AssetLibrary.Services.Models.Account;
using AssetLibrary.Services.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace AssetLibrary.Tests.Services
{
    [TestFixture]
    public class AccountServiceTests
    {
        private Mock<UserManager<User>> userManagerMock = null!;
        private Mock<SignInManager<User>> signInManagerMock = null!;
        private AccountService service = null!;

        [SetUp]
        public void SetUp()
        {
            userManagerMock = CreateUserManagerMock();
            signInManagerMock = CreateSignInManagerMock(userManagerMock.Object);
            service = new AccountService(userManagerMock.Object, signInManagerMock.Object);
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task LoginAsync_PassesCredentialsAndReturnsSignInResult(bool rememberMe)
        {
            LoginViewModel model = new() { Username = "ada", Password = "secret", RememberMe = rememberMe };
            SignInResult expected = SignInResult.Success;
            signInManagerMock
                .Setup(manager => manager.PasswordSignInAsync("ada", "secret", rememberMe, false))
                .ReturnsAsync(expected);

            SignInResult result = await service.LoginAsync(model);

            Assert.That(result, Is.SameAs(expected));
            signInManagerMock.Verify(manager => manager.PasswordSignInAsync("ada", "secret", rememberMe, false), Times.Once);
        }

        [Test]
        public async Task LogoutAsync_DelegatesToSignInManager()
        {
            await service.LogoutAsync();

            signInManagerMock.Verify(manager => manager.SignOutAsync(), Times.Once);
        }

        [Test]
        public void CreateUser_CopiesRegistrationFieldsAndSetsUtcCreationTime()
        {
            RegisterViewModel model = CreateRegisterModel();
            DateTime startedAt = DateTime.UtcNow;

            User user = AccountService.CreateUser(model);

            DateTime finishedAt = DateTime.UtcNow;
            Assert.Multiple(() =>
            {
                Assert.That(user.UserName, Is.EqualTo(model.Username));
                Assert.That(user.Email, Is.EqualTo(model.Email));
                Assert.That(user.CompanyName, Is.EqualTo(model.CompanyName));
                Assert.That(user.FirstName, Is.EqualTo(model.FirstName));
                Assert.That(user.LastName, Is.EqualTo(model.LastName));
                Assert.That(user.Gender, Is.EqualTo(model.Gender));
                Assert.That(user.DateOfBirth, Is.EqualTo(model.DateOfBirth));
                Assert.That(user.City, Is.EqualTo(model.City));
                Assert.That(user.Country, Is.EqualTo(model.Country));
                Assert.That(user.CreatedOn.Kind, Is.EqualTo(DateTimeKind.Utc));
                Assert.That(user.CreatedOn, Is.InRange(startedAt, finishedAt));
            });
        }

        [Test]
        public async Task RegisterAsync_ReturnsCreateFailureWithoutAttemptingRoleAssignment()
        {
            RegisterViewModel model = CreateRegisterModel();
            IdentityResult failure = IdentityResult.Failed(new IdentityError { Code = "CreateFailed", Description = "Create failed" });
            userManagerMock.Setup(manager => manager.CreateAsync(It.IsAny<User>(), model.Password)).ReturnsAsync(failure);

            IdentityResult result = await service.RegisterAsync(model);

            Assert.That(result, Is.SameAs(failure));
            userManagerMock.Verify(manager => manager.AddToRoleAsync(It.IsAny<User>(), It.IsAny<string>()), Times.Never);
            userManagerMock.Verify(manager => manager.DeleteAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public async Task RegisterAsync_CreatesUserAndAssignsDefaultUserRole()
        {
            RegisterViewModel model = CreateRegisterModel();
            User? createdUser = null;
            userManagerMock.Setup(manager => manager.CreateAsync(It.IsAny<User>(), model.Password))
                .Callback<User, string>((user, _) => createdUser = user)
                .ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.AddToRoleAsync(It.IsAny<User>(), CommonApplicationConstants.UserRole))
                .ReturnsAsync(IdentityResult.Success);

            IdentityResult result = await service.RegisterAsync(model);

            Assert.That(result.Succeeded, Is.True);
            Assert.That(createdUser, Is.Not.Null);
            Assert.That(createdUser!.UserName, Is.EqualTo(model.Username));
            Assert.That(createdUser.Email, Is.EqualTo(model.Email));
            userManagerMock.Verify(manager => manager.CreateAsync(It.IsAny<User>(), model.Password), Times.Once);
            userManagerMock.Verify(manager => manager.AddToRoleAsync(createdUser, CommonApplicationConstants.UserRole), Times.Once);
            userManagerMock.Verify(manager => manager.DeleteAsync(It.IsAny<User>()), Times.Never);
        }

        [Test]
        public async Task RegisterAsync_DeletesCreatedUserAndReturnsRoleFailureWhenRoleAssignmentFails()
        {
            RegisterViewModel model = CreateRegisterModel();
            User? createdUser = null;
            IdentityResult roleFailure = IdentityResult.Failed(new IdentityError { Code = "RoleFailed", Description = "Role failed" });
            userManagerMock.Setup(manager => manager.CreateAsync(It.IsAny<User>(), model.Password))
                .Callback<User, string>((user, _) => createdUser = user)
                .ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.AddToRoleAsync(It.IsAny<User>(), CommonApplicationConstants.UserRole))
                .ReturnsAsync(roleFailure);
            userManagerMock.Setup(manager => manager.DeleteAsync(It.IsAny<User>())).ReturnsAsync(IdentityResult.Success);

            IdentityResult result = await service.RegisterAsync(model);

            Assert.That(result, Is.SameAs(roleFailure));
            userManagerMock.Verify(manager => manager.DeleteAsync(createdUser!), Times.Once);
        }

        [Test]
        public async Task RegisterAsync_CombinesRoleAndCleanupErrorsWhenCompensatingDeleteFails()
        {
            RegisterViewModel model = CreateRegisterModel();
            IdentityError roleError = new() { Code = "RoleFailed", Description = "Role failed" };
            IdentityError deleteError = new() { Code = "DeleteFailed", Description = "Delete failed" };
            userManagerMock.Setup(manager => manager.CreateAsync(It.IsAny<User>(), model.Password)).ReturnsAsync(IdentityResult.Success);
            userManagerMock.Setup(manager => manager.AddToRoleAsync(It.IsAny<User>(), CommonApplicationConstants.UserRole))
                .ReturnsAsync(IdentityResult.Failed(roleError));
            userManagerMock.Setup(manager => manager.DeleteAsync(It.IsAny<User>())).ReturnsAsync(IdentityResult.Failed(deleteError));

            IdentityResult result = await service.RegisterAsync(model);

            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Errors.Select(error => error.Code), Is.EqualTo(new[] { "RoleFailed", "DeleteFailed" }));
            Assert.That(result.Errors.Select(error => error.Description), Is.EqualTo(new[] { "Role failed", "Delete failed" }));
        }

        private static RegisterViewModel CreateRegisterModel() => new()
        {
            Username = "ada",
            Email = "ada@example.com",
            ConfirmEmail = "ada@example.com",
            Password = "secret",
            ConfirmPassword = "secret",
            CompanyName = "Analytical Engines",
            FirstName = "Ada",
            LastName = "Lovelace",
            Gender = Gender.Female,
            DateOfBirth = new DateTime(1815, 12, 10),
            City = "London",
            Country = "United Kingdom"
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

        private static Mock<SignInManager<User>> CreateSignInManagerMock(UserManager<User> userManager)
        {
            Mock<IHttpContextAccessor> contextAccessorMock = new();
            Mock<IUserClaimsPrincipalFactory<User>> claimsFactoryMock = new();
            IOptions<IdentityOptions> options = Options.Create(new IdentityOptions());
            Mock<IAuthenticationSchemeProvider> schemesMock = new();
            IUserConfirmation<User> confirmation = Mock.Of<IUserConfirmation<User>>();

            return new Mock<SignInManager<User>>(
                userManager,
                contextAccessorMock.Object,
                claimsFactoryMock.Object,
                options,
                Mock.Of<ILogger<SignInManager<User>>>(),
                schemesMock.Object,
                confirmation);
        }
    }
}
