using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text.Json;

namespace KnitFlow_UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly ApiClientService _api;

        public SettingsController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var settings = await _api.GetAsync<WorkshopSettingsViewModel>("api/Settings");
            if (settings == null)
            {
                settings = new WorkshopSettingsViewModel();
                ViewBag.ApiWarning = "Atölye ayarları API'den okunamadı.";
            }

            return View(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int machineCount, string dailyWorkHours)
        {
            var normalized = (dailyWorkHours ?? "23").Replace(',', '.');
            if (!decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var hours))
            {
                TempData["Error"] = "Günlük çalışma saati geçerli bir sayı olmalıdır.";
                return RedirectToAction("Index");
            }

            var payload = new
            {
                MachineCount = machineCount,
                DailyWorkHours = hours
            };

            var response = await _api.PutAsync("api/Settings", payload);
            var body = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = ExtractMessage(body, "Atölye ayarları kaydedildi ve ML tahminleri güncellendi.");
            }
            else
            {
                TempData["Error"] = ExtractMessage(body, "Ayarlar kaydedilirken hata oluştu.");
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RetrainMl()
        {
            HttpResponseMessage response;
            try
            {
                response = await _api.PostAsync("api/Ml/retrain");
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "API sunucusuna ulaşılamadı.";
                return RedirectToAction("Index");
            }

            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = ExtractMessage(body, "ML modelleri yeniden eğitilemedi. Python FastAPI servisinin açık olduğundan emin olun.");
                return RedirectToAction("Index");
            }

            try
            {
                var result = JsonSerializer.Deserialize<MlRetrainResponseViewModel>(body);
                var bag = result?.Training?.BagMetrics;
                var risk = result?.Training?.DelayRiskMetrics;

                if (bag != null)
                {
                    TempData["MlR2"] = bag.R2Score.ToString("0.000", CultureInfo.InvariantCulture);
                    TempData["MlMae"] = $"{bag.MaeMinutes.ToString("0.0", CultureInfo.InvariantCulture)} dk";
                    TempData["MlRmse"] = $"{bag.RmseMinutes.ToString("0.0", CultureInfo.InvariantCulture)} dk";
                    TempData["MlBagInfo"] = $"RandomForestRegressor • {bag.TrainSamples} eğitim / {bag.TestSamples} test";
                }

                if (risk != null)
                {
                    TempData["MlAcc"] = $"%{(risk.Accuracy * 100):0}";
                    TempData["MlF1"] = $"Sınıflandırma skoru (F1: {risk.F1Score.ToString("0.00", CultureInfo.InvariantCulture)})";
                    TempData["MlOrderInfo"] = $"RandomForestClassifier • {risk.TrainSamples} eğitim / {risk.TestSamples} test";
                }
            }
            catch
            {
              
            }

            TempData["Success"] = "ML modelleri (.pkl) güncel PostgreSQL verisiyle yeniden eğitildi ve aktif sipariş tahminleri yenilendi!";
            return RedirectToAction("Index");
        }

        private static string ExtractMessage(string rawBody, string fallback)
        {
            if (string.IsNullOrWhiteSpace(rawBody))
                return fallback;

            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                    return msg.GetString() ?? fallback;
                if (doc.RootElement.TryGetProperty("detail", out var detail))
                    return detail.GetString() ?? fallback;
            }
            catch
            {
                return rawBody.Trim().Trim('"');
            }

            return fallback;
        }
    }
}