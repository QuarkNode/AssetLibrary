using AssetLibrary.Services.Models.Admin;
using AssetLibrary.Services.Models.Common;

namespace AssetLibrary.Services.Contracts
{
    public interface IAdminUserService
    {
        Task<PagedResult<AdminUserViewModel>> GetAllUsersAsync(
            string? searchTerm = null,
            string? roleFilter = null,
            string? statusFilter = null,
            int page = 1,
            int pageSize = 10);

        Task<AdminUserDetailsViewModel?> GetUserDetailsAsync(int id);

        Task<EditAdminUserViewModel?> GetUserForEditAsync(int id);

        Task<bool> UpdateUserAsync(EditAdminUserViewModel model);
    }
}
