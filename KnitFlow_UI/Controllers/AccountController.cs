using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;

namespace KnitFlow_UI.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApiClientService _api;

        public AccountController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet("/Account/Login")]
        [HttpGet("/login")]
        public IActionResult Login()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Dashboard");

                return RedirectToAction("Index", "Packaging");
            }

            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.UserName) || string.IsNullOrWhiteSpace(model.Password))
            {
                ViewBag.LoginError = "Kullanıcı adı ve şifre boş bırakılamaz.";
                return View(model);
            }

            HttpResponseMessage response;
            try
            {
                response = await _api.PostAsync("api/Auth/login", model);
            }
            catch (HttpRequestException)
            {
                ViewBag.LoginError = "API sunucusuna bağlanılamadı. KnitFlow_Api'nin çalıştığından emin olun.";
                return View(model);
            }

            if (!response.IsSuccessStatusCode)
            {
                var rawMessage = await response.Content.ReadAsStringAsync();
                var cleanMessage = rawMessage.Trim().Trim('"');

                if (cleanMessage.Contains("Engel", StringComparison.OrdinalIgnoreCase))
                {
                    ViewBag.IpBanMessage = cleanMessage;
                }
                else
                {
                    ViewBag.LoginError = string.IsNullOrWhiteSpace(cleanMessage)
                        ? "Kullanıcı adı veya şifre hatalı."
                        : cleanMessage;
                }

                return View(model);
            }

            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var data = await response.Content.ReadFromJsonAsync<LoginResponseViewModel>(jsonOptions);

            if (data == null || string.IsNullOrEmpty(data.Token))
            {
                ViewBag.LoginError = "Giriş yanıtı okunamadı.";
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, data.UserId.ToString()),
                new Claim(ClaimTypes.Name, data.FullName),
                new Claim(ClaimTypes.Role, data.Role),
                new Claim("JwtToken", data.Token)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(data.ExpiresAt, DateTimeKind.Utc))
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProperties);

            TempData["LoginSuccess"] = $"Hoş geldiniz, {data.FullName} ({data.Role})";

            if (data.Role == "Admin")
                return RedirectToAction("Index", "Dashboard");

            return RedirectToAction("Index", "Packaging");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return Content("Bu sayfaya erişim yetkiniz bulunmamaktadır.");
        }
    }
}