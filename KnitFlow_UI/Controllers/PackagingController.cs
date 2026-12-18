using KnitFlow_UI.Models;
using KnitFlow_UI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_UI.Controllers
{
    [Authorize]
    public class PackagingController : Controller
    {
        private readonly ApiClientService _api;

        public PackagingController(ApiClientService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var endpoint = "api/Orders?Page=1&pageSize=100";
            if (!string.IsNullOrWhiteSpace(search))
            {
                endpoint += "&search=" + Uri.EscapeDataString(search.Trim());
            }

            var paged = await _api.GetAsync<PagedResultViewModel<OrderListItemViewModel>>(endpoint);

            var activeOrders = new List<OrderListItemViewModel>();
            if (paged != null && paged.Items != null)
            {
                foreach(var order in paged.Items)
                {
                   if(order.Status != "Tamamlandı")
                    {
                        activeOrders.Add(order);
                    }
                }
            }
            ViewBag.Search = search;
            return View(activeOrders);
        }


        [HttpGet]
        public async Task<IActionResult> Variants(long id)
        {
            var order = await _api.GetAsync<OrderDetailViewModel>($"api/Orders/{id}");
            if (order == null)
            {
                TempData["Error"] = $"ORD-{id} siparişi bulunamadı.";
                return RedirectToAction("Index");
            }
            return View(order);
        }

        [HttpGet]
        public async Task<IActionResult> Bags(long orderNo, long distributionId)
        {
            var order = await _api.GetAsync<OrderDetailViewModel>($"api/Orders/{orderNo}");
            if(order == null)
            {
                TempData["Error"] = $"ORD-{orderNo} siparişi bulunamadı.";
                return RedirectToAction("Index");
            }

            OrderDistributionDetailViewModel? selectedDist = null;
            foreach(var d in order.Distributions)
            {
                if(d.DistributionId == distributionId)
                {
                    selectedDist = d;
                    break;
                }
            }

            if (selectedDist == null)
            {
                TempData["Error"] = "Seçilen renk/beden kırılımı bulnamadı.";
                return RedirectToAction("Variants", new { id = orderNo });
            }

            var bags = await _api.GetAsync<List<PackagingBagViewModel>>($"api/Packaging/distribution/{distributionId}/bags");
            if(bags == null)
            {
                bags = new List<PackagingBagViewModel>();
            }

            var vm = new PackagingBagsPageViewModel
            {
                Order = order,
                Distribution = selectedDist,
                Bags = bags
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartComponent(long orderNo, long distributionId, long bagComponentId)
        {
            var response = await _api.PostAsync($"api/Packaging/components/{bagComponentId}/start");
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
                    message = "Parça başlatılmadı.";
                }
                TempData["Error"] = message;
            }
            return RedirectToAction("Bags", new { orderNo, distributionId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteComponent(long orderNo, long distributionId, long bagComponentId, int actualQty, string? deviationNote)
        {
            var body = new CompleteComponentViewModel();
            body.ActualQty = actualQty;

            if (string.IsNullOrWhiteSpace(deviationNote))
            {
                body.DeviationNote = null;
            }
            else
            {
                body.DeviationNote = deviationNote.Trim();
            }

            var response = await _api.PostAsync($"api/Packaging/components/{bagComponentId}/complete", body);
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
                    message = "Parça tamamlanmadı.";
                }
                TempData["Error"] = message;
            }
            return RedirectToAction("Bags", new {orderNo, distributionId});
        }
    }
}
