using KnitFlow_Api.Dtos.PackagingDto;

namespace KnitFlow_Api.Services.PackagingServices
{
    public interface IPackagingService
    {
        Task<List<ResultBagDto>> GetBagsByDistributionAsync(long distributionId);
        Task<(bool Success, string Message)> StartComponentAsync(long BagComponentId, long OperatorId);
        Task<(bool Success, string Message)> CompleteComponentAsync(long BagComponentId, CompleteComponentDto completeComponentDto, long OperatorId);
        Task<(bool Success, string Message)> AdminUpdateBagAsync(long BagId, AdminUpdateBagDto dto, long OperatorId);
    }
}
