using KnitFlow_Api.Dtos.AuthDto;
using KnitFlow_Api.Services.AuthServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using DotNetEnv;
using System.Net;
using System.Security.Cryptography;
using System.Text;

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
            var ip = GetClientIp();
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

        private string GetClientIp()
        {
            var connIp = HttpContext.Connection.RemoteIpAddress;
            if (connIp != null && connIp.IsIPv4MappedToIPv6)
            {
                connIp = connIp.MapToIPv4();
            }

            var canTrustProxyHeader = false;
            var expectedKey = Env.GetString("INTERNAL_PROXY_KEY");

            if (!string.IsNullOrWhiteSpace(expectedKey))
            {
                var incomingKey = Request.Headers["X-Internal-Key"].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(incomingKey))
                {
                    var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
                    var incomingBytes = Encoding.UTF8.GetBytes(incomingKey);
                    if (expectedBytes.Length == incomingBytes.Length &&
                        CryptographicOperations.FixedTimeEquals(expectedBytes, incomingBytes))
                    {
                        canTrustProxyHeader = true;
                    }
                }
            }
            else if (connIp != null && IPAddress.IsLoopback(connIp))
            {
                canTrustProxyHeader = true;
            }

            if (canTrustProxyHeader)
            {
                var forwardedIpText = Request.Headers["X-Client-IP"].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(forwardedIpText) &&
                    IPAddress.TryParse(forwardedIpText.Trim(), out var parsedIp))
                {
                    return NormalizeIp(parsedIp);
                }
            }

            if (connIp == null)
            {
                return "unknown";
            }

            return NormalizeIp(connIp);
        }

        private static string NormalizeIp(IPAddress ip)
        {
            if (ip.IsIPv4MappedToIPv6)
            {
                ip = ip.MapToIPv4();
            }

            var text = ip.ToString();
            if (text == "::1")
            {
                return "127.0.0.1";
            }

            return text;
        }
    }
}
