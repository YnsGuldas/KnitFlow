using KnitFlow_Api.Services.LogServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles ="Admin")]
    public class LogsController : ControllerBase
    {
        private readonly ILogsServices _logsServices;

        public LogsController(ILogsServices logsServices)
        {
            _logsServices = logsServices;
        }


        [HttpGet]
        public async Task<IActionResult> GetLogs([FromQuery] string? search, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate, [FromQuery] string? logType, [FromQuery] int Page = 1, [FromQuery] int PageSize = 7)
        {
            var logs = await _logsServices.GetLogsAsync(search, startDate, endDate, logType, Page, PageSize);
            return Ok(logs);
        }
    }
}
