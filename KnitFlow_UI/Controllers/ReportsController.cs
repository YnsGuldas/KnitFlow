using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace KnitFlow_UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApiClientService _api;

        public ReportsController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string period = "weekly",
            long? orderNo = null,
            string? search = null,
            string diffType = "*",
            string? startDate = null,
            string? endDate = null,
            int page = 1)
        {
            if (period != "weekly" && period != "monthly" && period != "all")
            {
                period = "weekly";
            }

            if (page < 1)
            {
                page = 1;
            }

            if (string.IsNullOrWhiteSpace(diffType))
            {
                diffType = "*";
            }

            // 1. Özet KPI + Grafik + ML Tahmin verisi
            var summaryUrl = $"api/Reports/summary?period={period}";
            if (orderNo.HasValue)
            {
                summaryUrl += $"&orderNo={orderNo.Value}";
            }

            var summary = await _api.GetAsync<ReportSummaryViewModel>(summaryUrl);
            if (summary == null)
            {
                summary = new ReportSummaryViewModel();
                ViewBag.ApiWarning = "Rapor özeti API'den alınamadı.";
            }

            // 2. Sapma tablosu (7'şerli Dapper sayfalama)
            var devUrl = BuildDeviationsUrl(orderNo, search, diffType, startDate, endDate, page, 7);
            var deviations = await _api.GetAsync<DeviationPagedResultViewModel>(devUrl);
            if (deviations == null)
            {
                deviations = new DeviationPagedResultViewModel
                {
                    Page = page,
                    PageSize = 7
                };
            }

            // 3. Sipariş seçici alt paneli için sipariş listesi
            var ordersPaged = await _api.GetAsync<PagedResultViewModel<ReportOrderOptionViewModel>>("api/Orders?page=1&pageSize=200");
            var orderOptions = new List<ReportOrderOptionViewModel>();
            if (ordersPaged != null && ordersPaged.Items != null)
            {
                orderOptions = ordersPaged.Items;
            }

            // 4. Atölye makine ve saat ayarları
            var settings = await _api.GetAsync<WorkshopSettingsViewModel>("api/Settings");
            if (settings == null)
            {
                settings = new WorkshopSettingsViewModel();
            }

            // Seçili sipariş başlığını oluştur
            var selectedLabel = "Tüm Siparişler (Aktif & Geçmiş)";
            if (orderNo.HasValue)
            {
                selectedLabel = $"ORD-{orderNo.Value}";
                foreach (var opt in orderOptions)
                {
                    if (opt.OrderNo == orderNo.Value)
                    {
                        selectedLabel = $"ORD-{opt.OrderNo} • {opt.OrderName}";
                        break;
                    }
                }
            }

            var vm = new ReportsPageViewModel
            {
                Summary = summary,
                Deviations = deviations,
                OrderOptions = orderOptions,
                Settings = settings,
                Period = period,
                SelectedOrderNo = orderNo,
                SelectedOrderLabel = selectedLabel,
                Search = search,
                DiffType = diffType,
                StartDate = startDate,
                EndDate = endDate
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(
            long? orderNo = null,
            string? search = null,
            string diffType = "*",
            string? startDate = null,
            string? endDate = null)
        {
            var url = BuildDeviationsUrl(orderNo, search, diffType, startDate, endDate, 1, 1000);
            var data = await _api.GetAsync<DeviationPagedResultViewModel>(url);

            var sb = new StringBuilder();
            sb.AppendLine("Sipariş No;Müşteri;Model;Renk / Beden;Tarih;Planlanan;Paketlenen;Fark;Sapma Nedeni");

            if (data != null && data.Items != null)
            {
                foreach (var item in data.Items)
                {
                    var tarih = "-";
                    if (item.CompletedAt.HasValue)
                    {
                        tarih = item.CompletedAt.Value.ToLocalTime().ToString("dd.MM.yyyy");
                    }

                    var fark = item.NetDiff > 0
                        ? $"+{item.NetDiff}"
                        : item.NetDiff.ToString();

                    var lines = new string[]
                    {
                        CsvEscape($"ORD-{item.OrderNo}"),
                        CsvEscape(item.CustomerName),
                        CsvEscape(item.OrderName),
                        CsvEscape(item.VariantLabel),
                        CsvEscape(tarih),
                        item.PlannedQty.ToString(),
                        item.PackedQty.ToString(),
                        CsvEscape(fark),
                        CsvEscape(item.DeviationNote ?? "")
                    };
                    sb.AppendLine(string.Join(";", lines));
                }
            }

            // Türkçe Excel karakterleri bozmasın diye UTF-8 BOM ekliyoruz
            var preamble = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
            var resultBytes = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, resultBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, resultBytes, preamble.Length, contentBytes.Length);

            var fileName = $"eksik-fazla-raporu-{DateTime.Now:yyyyMMdd}.csv";
            return File(resultBytes, "text/csv; charset=utf-8", fileName);
        }

        private static string BuildDeviationsUrl(
            long? orderNo,
            string? search,
            string diffType,
            string? startDate,
            string? endDate,
            int page,
            int pageSize)
        {
            var parts = new List<string>
            {
                $"page={page}",
                $"pageSize={pageSize}"
            };

            if (orderNo.HasValue)
            {
                parts.Add($"orderNo={orderNo.Value}");
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                parts.Add($"search={Uri.EscapeDataString(search.Trim())}");
            }

            if (diffType == "Eksik" || diffType == "Fazla")
            {
                parts.Add($"diffType={Uri.EscapeDataString(diffType)}");
            }

            if (!string.IsNullOrWhiteSpace(startDate))
            {
                parts.Add($"startDate={Uri.EscapeDataString(startDate)}");
            }

            if (!string.IsNullOrWhiteSpace(endDate))
            {
                parts.Add($"endDate={Uri.EscapeDataString(endDate)}");
            }

            return "api/Reports/deviations?" + string.Join("&", parts);
        }

        private static string CsvEscape(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            var cleaned = value.Replace("\r", " ").Replace("\n", " ").Replace("\"", "\"\"");
            return $"\"{cleaned}\"";
        }
    }
}
