using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class BannedIpsController : Controller
    {
        private readonly ApiClientService _api;

        public BannedIpsController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var list = await _api.GetAsync<List<BannedIpViewModel>>("api/Auth/banned-ips");
            return View(list ?? new List<BannedIpViewModel>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unban(long id, string? ipAddress)
        {
            var response = await _api.PostAsync($"api/Auth/unban/{id}");
            var message = (await response.Content.ReadAsStringAsync()).Trim().Trim('"');

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = !string.IsNullOrWhiteSpace(ipAddress)
                    ? $"{ipAddress} IP adresinin engeli kaldırıldı."
                    : (string.IsNullOrWhiteSpace(message) ? "IP engeli kaldırıldı." : message);
            }
            else
            {
                TempData["Error"] = string.IsNullOrWhiteSpace(message) ? "Engel kaldırılamadı." : message;
            }

            return RedirectToAction("Index");
        }
    }
}