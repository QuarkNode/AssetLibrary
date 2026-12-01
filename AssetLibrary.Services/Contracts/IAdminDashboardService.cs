using AssetLibrary.Services.Models.Admin;

namespace AssetLibrary.Services.Contracts
{
    public interface IAdminDashboardService
    {
        Task<AdminDashboardViewModel> GeTotalUsersAsync();
    }
}
