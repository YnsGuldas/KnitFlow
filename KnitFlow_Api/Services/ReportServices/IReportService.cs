using KnitFlow_Api.Dtos.ReportDto;

namespace KnitFlow_Api.Services.ReportServices
{
    public interface IReportService
    {
        Task<DashboardDto> GetDashboardAsync();
    }
}
