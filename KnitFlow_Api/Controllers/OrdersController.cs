using KnitFlow_Api.Dtos.OrderDto;
using KnitFlow_Api.Services.OrderServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KnitFlow_Api.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }
        [HttpGet]
        public async Task<IActionResult> GetOrders(
            [FromQuery] string? search,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] string? status,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 7)
        {
            var result = await _orderService.GetOrderAsync(search, startDate, endDate, status, page, pageSize);
            return Ok(result);
        }

        [HttpGet("{orderNo}")]
        public async Task<IActionResult> GetOrderDetails(long orderNo)
        {
            var details = await _orderService.GetOrderDetailsAsync(orderNo);
            return details ==null ? NotFound("Sipariş bulunamadı.") : Ok(details);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> CreateOrder(CreateOrderDto dto)
        {
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var(success, message, orderNo) = await _orderService.CreateOrderAsync(dto, userId);
            return success ? Ok(new {orderNo,message}) : BadRequest(message);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{orderNo}")]
        public async Task<IActionResult> DeleteOrder(long orderNo)
        {
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var (success, message) = await _orderService.DeleteOrderAsync(orderNo, userId);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

    }
}
