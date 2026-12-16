using KnitFlow_Api.Services.MlServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace KnitFlow_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class MlController : ControllerBase
    {
        private readonly IMlService _mlService;

        public MlController(IMlService mlService)
        {
            _mlService = mlService;
        }


        [HttpPost("retrain")]
        public async Task<IActionResult> Retrain()
        {
            var adminUserId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await _mlService.RetrainModelsAsync(adminUserId);
            return new ContentResult
            {
                StatusCode = result.StatusCode,
                Content = result.JsonBody,
                ContentType = "application/json"
            };
        }
    }
}