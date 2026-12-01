namespace AssetLibrary.Services.Services

{
    using AssetLibrary.Data.Models;

    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Models.Admin;
    using AssetLibrary.Services.Models.Common;

    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;

    using static AssetLibrary.Data.Common.CommonApplicationConstants;
    public class AdminUserService : IAdminUserService
    {
        private readonly UserManager<User> userManager;
        public AdminUserService(UserManager<User> userManager)
        {
            this.userManager = userManager;
        }

        public async Task<PagedResult<AdminUserViewModel>> GetAllUsersAsync(
            string? searchTerm = null,
            string? roleFilter = null,
            string? statusFilter = null,
            int page = 1,
            int pageSize = 10)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);

            var users = await userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.Id)
                .ToListAsync();

            var result = new List<AdminUserViewModel>();

            foreach (var user in users)
            {
                var roles = await userManager.GetRolesAsync(user);

                result.Add(new AdminUserViewModel
                {
                    Id = user.Id,
                    Username = user.UserName ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Role = roles.Contains(AdminRole) ? AdminRole : UserRole,
                    IsDeleted = user.IsDeleted,
                    CreatedOn = user.CreatedOn
                });
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();

                result = result.Where(u =>
                    u.Username.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    u.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    u.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    u.LastName.Contains(term, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            if (!string.IsNullOrWhiteSpace(roleFilter))
            {
                result = result
                    .Where(u => u.Role.Equals(roleFilter, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            if (!string.IsNullOrWhiteSpace(statusFilter))
            {
                if (statusFilter.Equals(StatusActive, StringComparison.OrdinalIgnoreCase))
                {
                    result = result.Where(u => !u.IsDeleted).ToList();
                }
                else if (statusFilter.Equals(StatusDeleted, StringComparison.OrdinalIgnoreCase))
                {
                    result = result.Where(u => u.IsDeleted).ToList();
                }
            }

            var totalItems = result.Count;

            var pagedItems = result
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new PagedResult<AdminUserViewModel>
            {
                Items = pagedItems,
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalItems
            };
        }

        public async Task<AdminUserDetailsViewModel?> GetUserDetailsAsync(int id)
        {
            var user = await userManager.FindByIdAsync(id.ToString());

            if (user == null)
            {
                return null;
            }

            var roles = await userManager.GetRolesAsync(user);

            return new AdminUserDetailsViewModel
            {
                Id = user.Id,
                Username = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Role = roles.Contains(AdminRole) ? AdminRole : UserRole,
                IsDeleted = user.IsDeleted,
                CreatedOn = user.CreatedOn,
                DeletedOn = user.DeletedOn,
                DateOfBirth = user.DateOfBirth,
                City = user.City,
                Country = user.Country,
                Gender = user.Gender
            };
        }

        public async Task<EditAdminUserViewModel?> GetUserForEditAsync(int id)
        {
            var user = await userManager.FindByIdAsync(id.ToString());

            if (user == null || user.IsDeleted)
            {
                return null;
            }

            var roles = await userManager.GetRolesAsync(user);

            return new EditAdminUserViewModel
            {
                Id = user.Id,
                Username = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender,
                City = user.City,
                Country = user.Country,
                Role = roles.Contains(AdminRole) ? AdminRole : UserRole
            };
        }

        public async Task<bool> UpdateUserAsync(EditAdminUserViewModel model)
        {
            var user = await userManager.FindByIdAsync(model.Id.ToString());

            if (user == null || user.IsDeleted)
            {
                return false;
            }

            if (model.Role != AdminRole && model.Role != UserRole)
            {
                return false;
            }

            user.UserName = model.Username;
            user.Email = model.Email;
            user.FirstName = model.FirstName;
            user.LastName = model.LastName;
            user.DateOfBirth = model.DateOfBirth ?? user.DateOfBirth;
            user.Gender = model.Gender ?? user.Gender;
            user.City = model.City ?? string.Empty;
            user.Country = model.Country ?? string.Empty;

            var updateResult = await userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                return false;
            }

            var currentRoles = await userManager.GetRolesAsync(user);

            if (currentRoles.Contains(model.Role))
            {
                return true;
            }

            var addResult = await userManager.AddToRoleAsync(user, model.Role);

            if (!addResult.Succeeded)
            {
                return false;
            }

            var removeResult = await userManager.RemoveFromRolesAsync(
                user,
                currentRoles);

            return removeResult.Succeeded;
        }
    }
}
