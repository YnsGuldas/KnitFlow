using KnitFlow_Api.Dtos.Common;
using KnitFlow_Api.Dtos.OrderDto;

namespace KnitFlow_Api.Services.OrderServices
{
    public interface IOrderService
    {
        Task<(bool Success, string Message, long? OrderNo)> CreateOrderAsync(CreateOrderDto dto, long CreatedByUserId);
        Task <PagedResultDto<ResultOrderDto>> GetOrderAsync(string? search, DateTime? startDate, DateTime? endDate,string? status, int page = 1, int pageSize = 7);
        Task<OrderDetailsDto?> GetOrderDetailsAsync(long orderNo);
        Task<(bool Success, string Message)> DeleteOrderAsync(long orderNo, long DeletedByUserId);
    }
}
