using KnitFlow_Api.Dtos.ReportDto;

namespace KnitFlow_Api.Services.ReportServices
{
    public interface IReportService
    {
        Task<DashboardDto> GetDashboardAsync();
        Task<ReportSummaryDto> GetReportSummaryAsync(string period = "weekly", long? orderNo = null);
        Task<DeviationPagedResultDto> GetDeviationsAsync(
            string? search,
            string? diffType,
            DateTime? startDate,
            DateTime? endDate,
            long? orderNo,
            int page = 1,
            int pageSize = 7);
    }
}
