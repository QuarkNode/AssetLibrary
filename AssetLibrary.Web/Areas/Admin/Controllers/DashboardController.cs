namespace AssetLibrary.Web.Areas.Admin.Controllers
{
    using AssetLibrary.Services.Contracts;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using static AssetLibrary.Data.Common.CommonApplicationConstants;

    [Area("Admin")]
    [Authorize(Roles = AdminRole)]
    public class DashboardController : Controller
    {
        private readonly IAdminDashboardService adminDashboardService;
        public DashboardController(IAdminDashboardService adminDashboardService)
        {
            this.adminDashboardService = adminDashboardService;
        }

        public async Task<IActionResult> Index()
        {
            var model = await adminDashboardService.GeTotalUsersAsync();

            return View(model);
        }
    }
}
