using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApiClientService _api;

        public DashboardController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var dashboard = await _api.GetAsync<DashboardViewModel>("api/Reports/dashboard");
            var settings = await _api.GetAsync<WorkshopSettingsViewModel>("api/Settings");

            if (dashboard == null)
            {
                dashboard = new DashboardViewModel();
                ViewBag.ApiWarning = "Dashboard verileri API'den alınamadı. API'nin açık olduğundan emin olun veya çıkış yapıp tekrar giriş yapın.";
            }

            dashboard.Settings = settings ?? new WorkshopSettingsViewModel();
            return View(dashboard);
        }
    }
}