using KnitFlow_Api.Dtos.AuthDto;
using KnitFlow_Api.Services.AuthServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KnitFlow_Api.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var (success, message, data) = await _authService.LoginAsync(dto, ip);

            return success ? Ok(data) : BadRequest(message);
        }

        [HttpGet("banned-ips")]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> GetBannedIps()
        {
            var bannedIps = await _authService.GetBannedIpsAsync();
            return Ok(bannedIps);
        }

        [HttpPost("unban/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Unban(long id)
        {
            var (success, message) = await _authService.UnbanAsync(id);
            return success ? Ok(message) : BadRequest(message);
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            return Ok(new
            {
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                FullName = User.Identity?.Name,
                Role = User.FindFirstValue(ClaimTypes.Role)
            });
        }
    }
}
