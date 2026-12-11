using KnitFlow_Api.Dtos.OrderDto;
using KnitFlow_Api.Dtos.PackagingDto;
using KnitFlow_Api.Entities;
using KnitFlow_Api.Services.PackagingServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KnitFlow_Api.Controllers
{
    [Route("api/[Controller]")]
    [ApiController]
    [Authorize]
    public class PackagingController : ControllerBase
    {

        private readonly IPackagingService _packagingService;

        public PackagingController(IPackagingService packagingService)
        {
            _packagingService = packagingService;
        }

        [HttpGet("distribution/{distributionId}/bags")]
        public async Task<IActionResult> GetBags(long distributionId)
        {
            var bags = await _packagingService.GetBagsByDistributionAsync(distributionId);
            return Ok(bags);
        }

        [HttpPost("components/{BagComponentId}/start")]
        public async Task<IActionResult> StartComponent(long BagComponentId)
        {
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var (success, message) = await _packagingService.StartComponentAsync(BagComponentId, userId);  
            return success ? Ok(message) : BadRequest(message);
        }

        [HttpPost("components/{BagComponentId}/complete")]
        public async Task<IActionResult> ComleteComponent(long BagComponentId, CompleteComponentDto dto)
        {
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var (success, message) = await _packagingService.CompleteComponentAsync(BagComponentId, dto, userId);
            return success ? Ok(message) : BadRequest(message);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("bags/{bagId}/admin-update")]
        public async Task<IActionResult> AdminUpdateBag(long bagId, AdminUpdateBagDto dto)
        {
            var adminId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var (success, message) = await _packagingService.AdminUpdateBagAsync(bagId,dto, adminId);
            return success ? Ok(message) : BadRequest(message);
        }

    }
}
