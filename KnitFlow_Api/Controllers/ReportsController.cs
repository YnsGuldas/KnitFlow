using KnitFlow_Api.Services.ReportServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnitFlow_Api.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class ReportsController : ControllerBase
    {
        
        private readonly IReportService _reportService;

        public ReportsController(IReportService reportService)
        {
            _reportService = reportService;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var Data = await _reportService.GetDashboardAsync();
            return Ok(Data);
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary([FromQuery] string period = "weekly", [FromQuery] long? orderNo = null)
        {
            var data = await _reportService.GetReportSummaryAsync(period, orderNo);
            return Ok(data);
        }

        [HttpGet("deviations")]
        public async Task<IActionResult> GetDeviations(
            [FromQuery] string? search,
            [FromQuery] string? diffType,
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] long? orderNo,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 7)
        {
            var data = await _reportService.GetDeviationsAsync(search, diffType, startDate, endDate, orderNo, page, pageSize);
            return Ok(data);
        }
    }
}
