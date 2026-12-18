using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;

namespace KnitFlow_UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly ApiClientService _api;

        public OrdersController(ApiClientService api)
        {
            _api = api;
        }

        // 1. Sipariş Listesi (Dapper 7'şerli sayfalama)
        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? startDate,
            string? endDate,
            string status = "*",
            int page = 1)
        {
            if (page < 1)
            {
                page = 1;
            }

            if (string.IsNullOrWhiteSpace(status))
            {
                status = "*";
            }

            var queryParts = new List<string>
            {
                $"page={page}",
                "pageSize=7"
            };

            if (!string.IsNullOrWhiteSpace(search))
            {
                queryParts.Add($"search={Uri.EscapeDataString(search.Trim())}");
            }

            if (!string.IsNullOrWhiteSpace(startDate))
            {
                queryParts.Add($"startDate={Uri.EscapeDataString(startDate)}");
            }

            if (!string.IsNullOrWhiteSpace(endDate))
            {
                queryParts.Add($"endDate={Uri.EscapeDataString(endDate)}");
            }

            if (status != "*")
            {
                queryParts.Add($"status={Uri.EscapeDataString(status)}");
            }

            var endpoint = "api/Orders?" + string.Join("&", queryParts);
            var paged = await _api.GetAsync<PagedResultViewModel<OrderListItemViewModel>>(endpoint);

            if (paged == null)
            {
                paged = new PagedResultViewModel<OrderListItemViewModel>
                {
                    Page = page,
                    PageSize = 7
                };
                ViewBag.ApiWarning = "Sipariş listesi API'den alınamadı.";
            }

            var vm = new OrdersListPageViewModel
            {
                Result = paged,
                Search = search,
                StartDate = startDate,
                EndDate = endDate,
                Status = status
            };

            return View(vm);
        }

        // 2. Yeni Sipariş Sayfası (GET)
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var settings = await _api.GetAsync<WorkshopSettingsViewModel>("api/Settings");
            if (settings == null)
            {
                settings = new WorkshopSettingsViewModel();
            }

            ViewBag.Settings = settings;
            return View(new CreateOrderViewModel());
        }

        // 3. Yeni Sipariş Kaydetme (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateOrderViewModel model)
        {
            // Boş bırakılan bileşen veya dağılım satırlarını temizle
            var cleanComponents = new List<CreateOrderComponentViewModel>();
            if (model.Components != null)
            {
                foreach (var comp in model.Components)
                {
                    if (!string.IsNullOrWhiteSpace(comp.ComponentName) && comp.Multiplier > 0 && comp.ComponentTime > 0)
                    {
                        cleanComponents.Add(comp);
                    }
                }
            }

            var cleanDistributions = new List<CreateOrderDistributionViewModel>();
            if (model.Distributions != null)
            {
                foreach (var dist in model.Distributions)
                {
                    if (!string.IsNullOrWhiteSpace(dist.Color) && !string.IsNullOrWhiteSpace(dist.Size) && dist.PlannedQty > 0)
                    {
                        if (dist.BatchNo < 1)
                        {
                            dist.BatchNo = 1;
                        }
                        cleanDistributions.Add(dist);
                    }
                }
            }

            model.Components = cleanComponents;
            model.Distributions = cleanDistributions;

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (long.TryParse(userIdStr, out var userId))
            {
                model.CreatedBy = userId;
            }

            if (model.Components.Count == 0 || model.Distributions.Count == 0)
            {
                ViewBag.Settings = await _api.GetAsync<WorkshopSettingsViewModel>("api/Settings") ?? new WorkshopSettingsViewModel();
                ViewBag.FormError = "En az 1 bileşen ve 1 geçerli renk/beden satırı girmelisiniz.";
                return View(model);
            }

            var response = await _api.PostAsync("api/Orders", model);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                ViewBag.Settings = await _api.GetAsync<WorkshopSettingsViewModel>("api/Settings") ?? new WorkshopSettingsViewModel();
                ViewBag.FormError = ExtractMessage(rawBody, "Sipariş oluşturulamadı.");
                return View(model);
            }

            long? createdOrderNo = null;
            var successMessage = "Sipariş ve çuvallar başarıyla oluşturuldu.";

            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("orderNo", out var orderNoEl) && orderNoEl.TryGetInt64(out var parsedNo))
                {
                    createdOrderNo = parsedNo;
                }
                if (doc.RootElement.TryGetProperty("message", out var msgEl))
                {
                    var apiMsg = msgEl.GetString();
                    if (!string.IsNullOrWhiteSpace(apiMsg))
                    {
                        successMessage = apiMsg;
                    }
                }
            }
            catch
            {
                // JSON parse edilemese bile sipariş oluşturuldu
            }

            TempData["Success"] = successMessage;

            if (createdOrderNo.HasValue)
            {
                return RedirectToAction("Detail", new { id = createdOrderNo.Value });
            }

            return RedirectToAction("Index");
        }

        // 4. Sipariş Detayı
        [HttpGet]
        public async Task<IActionResult> Detail(long id)
        {
            var order = await _api.GetAsync<OrderDetailViewModel>($"api/Orders/{id}");
            if (order == null)
            {
                TempData["Error"] = $"ORD-{id} siparişi bulunamadı.";
                return RedirectToAction("Index");
            }

            var summary = await _api.GetAsync<ReportSummaryViewModel>($"api/Reports/summary?period=all&orderNo={id}");
            if (summary == null)
            {
                summary = new ReportSummaryViewModel();
            }

            var settings = await _api.GetAsync<WorkshopSettingsViewModel>("api/Settings");
            if (settings == null)
            {
                settings = new WorkshopSettingsViewModel();
            }

            var vm = new OrderDetailPageViewModel
            {
                Order = order,
                Summary = summary,
                Settings = settings
            };

            return View(vm);
        }

        // 5. Yönetici Yetkisiyle Çuval Durumu ve Adet Güncelleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBagStatus(
            long orderNo,
            long bagId,
            string newStatus,
            int? actualQty,
            string? deviationNote)
        {
            var payload = new AdminUpdateBagViewModel
            {
                NewStatus = newStatus,
                ActualQty = actualQty,
                DeviationNote = string.IsNullOrWhiteSpace(deviationNote) ? null : deviationNote.Trim()
            };

            var response = await _api.PutAsync($"api/Packaging/bags/{bagId}/admin-update", payload);
            var rawBody = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = ExtractMessage(rawBody, "Çuval güncellendi.");
            }
            else
            {
                TempData["Error"] = ExtractMessage(rawBody, "Çuval güncellenemedi.");
            }

            return RedirectToAction("Detail", new { id = orderNo });
        }

        // 6. Siparişi Silme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            var response = await _api.DeleteAsync($"api/Orders/{id}");
            var rawBody = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                TempData["Success"] = ExtractMessage(rawBody, $"ORD-{id} siparişi silindi.");
            }
            else
            {
                TempData["Error"] = ExtractMessage(rawBody, "Sipariş silinemedi.");
            }

            return RedirectToAction("Index");
        }

        private static string ExtractMessage(string rawBody, string fallback)
        {
            if (string.IsNullOrWhiteSpace(rawBody))
            {
                return fallback;
            }

            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                {
                    return msg.GetString() ?? fallback;
                }
                if (doc.RootElement.TryGetProperty("detail", out var detail))
                {
                    return detail.GetString() ?? fallback;
                }
            }
            catch
            {
                return rawBody.Trim().Trim('"');
            }

            return fallback;
        }
    }
}
