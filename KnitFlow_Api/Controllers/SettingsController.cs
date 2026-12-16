using KnitFlow_Api.Dtos.SettingsDto;
using KnitFlow_Api.Services.SettingsServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KnitFlow_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class SettingsController : ControllerBase
    {
        private readonly ISettingsService _settingsService;

        public SettingsController(ISettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        [HttpGet]
        public async Task<IActionResult> GetSettings()
        {
            var data = await _settingsService.GetSettingsAsync();
            return Ok(data);
        }

        [HttpPut]
        public async Task<IActionResult> UpdateSettings([FromBody] UpdateWorkshopSettingsDto dto)
        {
            var adminUserId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var (success, message) = await _settingsService.UpdateSettingsAsync(dto, adminUserId);
            return success ? Ok(new {message}) : BadRequest(new { message });
        }

    }
}
