using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly ApiClientService _api;

        public UsersController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var users = await _api.GetAsync<List<UserItemViewModel>>("api/Users");
            if (users == null)
            {
                users = new List<UserItemViewModel>();
            }

            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            var response = await _api.PostAsync("api/Users", model);
            var message = await response.Content.ReadAsStringAsync();
            message = message.Trim().Trim('"');

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = message;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    message = "Kullanıcı oluşturulamadı.";
                }
                TempData["Error"] = message;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            long userId,
            string fullName,
            string userName,
            string? newPassword,
            string role,
            string status)
        {
            var model = new UpdateUserViewModel();
            model.UserId = userId;
            model.FullName = fullName;
            model.UserName = userName;
            model.Role = role;

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                model.NewPassword = null;
            }
            else
            {
                model.NewPassword = newPassword;
            }

            if (status == "Aktif")
            {
                model.IsActive = true;
            }
            else
            {
                model.IsActive = false;
            }

            var response = await _api.PutAsync("api/Users", model);
            var message = await response.Content.ReadAsStringAsync();
            message = message.Trim().Trim('"');

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = message;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    message = "Kullanıcı güncellenemedi.";
                }
                TempData["Error"] = message;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(long id)
        {
            var response = await _api.PatchAsync($"api/Users/{id}/toggle-status");
            var message = await response.Content.ReadAsStringAsync();
            message = message.Trim().Trim('"');

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = message;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    message = "Kullanıcı durumu değiştirilemedi.";
                }
                TempData["Error"] = message;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            var response = await _api.DeleteAsync($"api/Users/{id}");
            var message = await response.Content.ReadAsStringAsync();
            message = message.Trim().Trim('"');

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = message;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(message))
                {
                    message = "Kullanıcı silinemedi.";
                }
                TempData["Error"] = message;
            }

            return RedirectToAction("Index");
        }
    }
}