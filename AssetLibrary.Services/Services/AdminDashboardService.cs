namespace AssetLibrary.Services.Services
{
    using AssetLibrary.Data.Models;
    using AssetLibrary.Services.Contracts;
    using AssetLibrary.Services.Models.Admin;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;

    using static AssetLibrary.Data.Common.CommonApplicationConstants;
    public class AdminDashboardService : IAdminDashboardService
    {
        private readonly UserManager<User> userManager;
        public AdminDashboardService(UserManager<User> userManager)
        {
            this.userManager = userManager;
        }
        public async Task<AdminDashboardViewModel> GeTotalUsersAsync()
        {
            return new AdminDashboardViewModel
            {
                TotalUsers = await userManager.Users.CountAsync(),
                ActiveUsers = await userManager.Users.CountAsync(u => !u.IsDeleted),
                Administrators = (await userManager.GetUsersInRoleAsync(AdminRole)).Count,
                DeletedUsers = await userManager.Users.CountAsync(u => u.IsDeleted)
            };
        }
    }
}
