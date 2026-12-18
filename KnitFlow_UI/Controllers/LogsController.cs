using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_UI.Controllers
{
    [Authorize(Roles = "Admin")]
    public class LogsController : Controller
    {
        private readonly ApiClientService _api;

        public LogsController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? startDate,
            string? endDate,
            string? logType,
            int page = 1)
        {
            if (page < 1)
            {
                page = 1;
            }

            // API sorgu parametrelerini temizce birleştir
            var queryParts = new List<string>
            {
                $"Page={page}",
                "PageSize=7"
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

            if (!string.IsNullOrWhiteSpace(logType) && logType != "Tümü")
            {
                queryParts.Add($"logType={Uri.EscapeDataString(logType)}");
            }

            var endpoint = "api/Logs?" + string.Join("&", queryParts);
            var paged = await _api.GetAsync<PagedResultViewModel<LogItemViewModel>>(endpoint);

            if (paged == null)
            {
                paged = new PagedResultViewModel<LogItemViewModel>
                {
                    Page = page,
                    PageSize = 7
                };
                ViewBag.ApiWarning = "Log kayıtları API'den alınamadı.";
            }

            var vm = new LogsPageViewModel
            {
                Result = paged,
                Search = search,
                StartDate = startDate,
                EndDate = endDate,
                LogType = string.IsNullOrWhiteSpace(logType) ? "Tümü" : logType
            };

            return View(vm);
        }
    }
}
