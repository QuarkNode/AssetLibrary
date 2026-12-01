using AssetLibrary.Services.Contracts;
using AssetLibrary.Services.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using static AssetLibrary.Data.Common.CommonApplicationConstants;

namespace AssetLibrary.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = AdminRole)]
    public class UsersController : Controller
    {
        private readonly IAdminUserService adminUserService;
        public UsersController(IAdminUserService adminUserService)
        {
            this.adminUserService = adminUserService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, string? roleFilter, string? statusFilter, int page = 1)
        {
            var users = await adminUserService.GetAllUsersAsync(searchTerm, roleFilter, statusFilter, page);

            ViewBag.SearchTerm = searchTerm;
            ViewBag.RoleFilter = roleFilter;
            ViewBag.StatusFilter = statusFilter;

            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var user = await adminUserService.GetUserDetailsAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await adminUserService.GetUserForEditAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditAdminUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await adminUserService.UpdateUserAsync(model);

            if (!result)
            {
                ModelState.AddModelError(string.Empty, "Unable to update the user. Please check the information and try again.");

                return View(model);
            }

            TempData["SuccessMessage"] = "User updated successfully.";

            return RedirectToAction(nameof(Details), new { id = model.Id });
        }
    }
}
