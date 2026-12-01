using AssetLibrary.Data.Models;
using AssetLibrary.Web.Configurations;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

using static AssetLibrary.Data.Common.CommonApplicationConstants;

namespace AssetLibrary.Web.Infrastructure
{
    public class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole<int>>>();

            var userManager = services.GetRequiredService<UserManager<User>>();

            var options = services.GetRequiredService<IOptions<SeedingOptions>>().Value;

            string[] roles = { UserRole, AdminRole };

            // Create roles if they don't exist.
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(new IdentityRole<int> { Name = role });

                    if (!result.Succeeded)
                    {
                        var errors = string.Join("; ", result.Errors.Select(e => e.Description));

                        throw new InvalidOperationException($"Could not create role '{role}': {errors}");
                    }
                }
            }

            // Assign the User role to existing accounts without a role.
            var users = userManager.Users.ToList();

            foreach (var user in users)
            {
                if (!await userManager.IsInRoleAsync(user, UserRole) && !await userManager.IsInRoleAsync(user, AdminRole))
                {
                    var result = await userManager.AddToRoleAsync(user, UserRole);

                    if (!result.Succeeded)
                    {
                        var errors = string.Join("; ", result.Errors.Select(e => e.Description));

                        throw new InvalidOperationException($"Could not assign the User role to '{user.UserName}': {errors}");
                    }
                }
            }

            // Create the initial administrator if enabled.
            if (options.CreateAdministrator)
            {
                await CreateAdministratorAsync(userManager, options.Administrator);
            }
        }

        private static async Task CreateAdministratorAsync(UserManager<User> userManager, AdministratorOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Username) || string.IsNullOrWhiteSpace(options.Password))
            {
                throw new InvalidOperationException("Administrator creation is enabled, but the administrator configuration is incomplete.");
            }

            var admin = await userManager.FindByEmailAsync(options.Email);

            if (admin == null)
            {
                admin = new User
                {
                    UserName = options.Username,
                    Email = options.Email,
                    EmailConfirmed = true,

                    FirstName = options.FirstName,
                    LastName = options.LastName,
                    DateOfBirth = options.DateOfBirth,
                    Gender = options.Gender,
                    City = options.City,
                    Country = options.Country,

                    CreatedOn = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(admin, options.Password);

                if (!createResult.Succeeded)
                {
                    var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));

                    throw new InvalidOperationException($"Could not create administrator account: {errors}");
                }
            }

            if (!await userManager.IsInRoleAsync(admin, AdminRole))
            {
                var roleResult = await userManager.AddToRoleAsync(admin, AdminRole);

                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));

                    throw new InvalidOperationException($"Could not assign Administrator role: {errors}");
                }
            }
        }
    }
}