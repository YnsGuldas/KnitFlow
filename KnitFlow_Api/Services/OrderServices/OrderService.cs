using Dapper;
using KnitFlow_Api.Context;
using KnitFlow_Api.Dtos.Common;
using KnitFlow_Api.Dtos.OrderDto;
using KnitFlow_Api.Entities;
using KnitFlow_Api.Services.LogServices;
using KnitFlow_Api.Services.MlServices;
using Microsoft.EntityFrameworkCore;

namespace KnitFlow_Api.Services.OrderServices
{
    public class OrderService : IOrderService
    {
        private readonly IMlService _mlService;
        private readonly KnitFlowContext _context;
        private readonly DepperContext _depperContext;
        private readonly ILogsServices _logsServices;

        public OrderService(KnitFlowContext context, DepperContext depperContext, ILogsServices logsServices,IMlService mlService)
        {
            _context = context;
            _depperContext = depperContext;
            _logsServices = logsServices;
            _mlService = mlService;
        }

        public async Task<(bool Success, string Message, long? OrderNo)> CreateOrderAsync(Dtos.OrderDto.CreateOrderDto dto, long CreatedByUserId)
        {
            if (dto.BagCapacity <= 0)
            {
                return (false, "Çuval kapasitesi 0'dan büyük olmalıdır.", null);
            }

            if (dto.Components.Count == 0)
            {
                return (false, "En az 1 bileşen (parça) eklemelisiniz.", null);
            }

            if (dto.Distributions.Count == 0)
            {
                return (false, "En az 1 renk/beden dağılımı eklemelisiniz.", null);
            }

            var UserExists = await _context.Users.AnyAsync(x => x.UserId == CreatedByUserId);

            if (!UserExists)
            {
                return (false, "Siparişi oluşturan kullanıcı bulunamadı.", null);
            }

            var order = new Order
            {
                CustomerName = dto.CustomerName,
                OrderName = dto.OrderName,
                DeliveryDate = dto.DeliveryDate,
                BagCapacity = dto.BagCapacity,
                Status = "Bekliyor",
                CreatedBy = CreatedByUserId,
                CreatedAt = DateTime.UtcNow
            };

            var components = new List<ProductComponent>();

            foreach (var c in dto.Components)
            {
                var component = new ProductComponent
                {
                    ComponentName = c.ComponentName,
                    Multiplier = c.Multiplier,
                    ComponentTime = c.ComponentTime
                };
                order.ProductComponents.Add(component);
                components.Add(component);
            }


            int totalBags = 0;
            int totalKomple = 0;

            foreach (var d in dto.Distributions)
            {
                totalKomple += d.PlannedQty;

                var dist = new Distribution
                {
                    Color = d.Color,
                    BatchNo = d.BatchNo,
                    Size = d.Size,
                    PlannedQty = d.PlannedQty
                };

                int remaining = d.PlannedQty;
                int bagNo = 1;


                while (remaining > 0)
                {
                    int BagQty = Math.Min(dto.BagCapacity, remaining);

                    var bag = new Bag
                    {
                        BagNo = bagNo,
                        PlannedQty = BagQty,
                        Status = "Bekliyor",
                    };

                    foreach (var comp in components)
                    {
                        bag.BagComponents.Add(new BagComponent
                        {
                            ProductComponent = comp,
                            PlannedQty = BagQty * comp.Multiplier,
                            Status = "Bekliyor"
                        });
                    }

                    dist.Bags.Add(bag);

                    remaining -= BagQty;
                    bagNo++;
                    totalBags++;
                }
                order.Distributions.Add(dist);
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            await _logsServices.AddLogAsync(
        "Success",
        $"Yeni sipariş oluşturdu: ORD-{order.OrderNo} - {order.CustomerName} ({totalKomple} Komple, {totalBags} Çuval, {components.Count} Bileşen)",
        CreatedByUserId,
        order.OrderNo);

            await _mlService.TriggerPredictSafeAsync(); 

            return (true, $"ORD-{order.OrderNo} sipariş ve {totalBags} çuval başarıyla oluşturuldu.", order.OrderNo);
        }


        public async Task<PagedResultDto<ResultOrderDto>> GetOrderAsync(string? search, DateTime? startDate, DateTime? endDate, string? status, int page = 1, int pageSize = 7)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 7;

            var whereSql = " WHERE 1=1";
            var Parameters = new DynamicParameters();

            if (!string.IsNullOrEmpty(search))
            {
                whereSql += @" AND ('ORD-' || o.""OrderNo""::text ILIKE @Search
                 OR o.""CustomerName"" ILIKE @Search
                 OR o.""OrderName"" ILIKE @Search)";
                Parameters.Add("@Search", $"%{search.Trim()}%");
            }

            if (startDate.HasValue)
            {
                whereSql += @" AND o.""DeliveryDate"" >= @StartDate::date";
                Parameters.Add("@StartDate", startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                whereSql += @" AND o.""DeliveryDate"" <= @EndDate::date";
                Parameters.Add("@EndDate", endDate.Value.Date);
            }

            if (!string.IsNullOrWhiteSpace(status) && status != "*")
            {
                whereSql += @" AND o.""Status"" = @Status";
                Parameters.Add("@Status", status);
            }

            var countSql = @"SELECT COUNT(*) FROM ""Orders"" o" + whereSql;

            var dataSql = @"
            SELECT
            o.""OrderNo"",
            o.""CustomerName"",
            o.""OrderName"",
            o.""DeliveryDate"",
            o.""BagCapacity"",
            o.""Status"",
            COALESCE((SELECT SUM(pc.""Multiplier"") FROM ""ProductComponents"" pc WHERE pc.""OrderId"" = o.""OrderNo""), 0) AS ""ComponentCount"",
            COALESCE((SELECT SUM(pc.""Multiplier"" * pc.""ComponentTime"") FROM ""ProductComponents"" pc WHERE pc.""OrderId"" = o.""OrderNo""), 0) AS ""KompleMinutes"",
            COALESCE((SELECT SUM(d.""PlannedQty"") FROM ""Distribution"" d WHERE d.""OrderId"" = o.""OrderNo""), 0) AS ""PlannedQty"",
            COALESCE((SELECT SUM(COALESCE(b.""ActualQty"", 0)) FROM ""Bags"" b JOIN ""Distribution"" d ON d.""DistributionId"" = b.""DistributionId"" WHERE d.""OrderId"" = o.""OrderNo""), 0) AS ""PackedQty"",
            COALESCE((SELECT COUNT(*) FROM ""Bags"" b JOIN ""Distribution"" d ON d.""DistributionId"" = b.""DistributionId"" WHERE d.""OrderId"" = o.""OrderNo""), 0) AS ""TotalBags"",
            COALESCE((SELECT COUNT(*) FROM ""Bags"" b JOIN ""Distribution"" d ON d.""DistributionId"" = b.""DistributionId"" WHERE d.""OrderId"" = o.""OrderNo"" AND b.""Status"" = 'Tamamlandı'), 0) AS ""CompletedBags""
        FROM ""Orders"" o"
        + whereSql
        + @" ORDER BY o.""OrderNo"" DESC
             LIMIT @PageSize OFFSET @Offset";

            Parameters.Add("PageSize", pageSize);
            Parameters.Add("Offset", (page - 1) * pageSize);

            using var connection = _depperContext.CreateConnection();
            var totalCount = await connection.ExecuteScalarAsync<int>(countSql, Parameters);
            var items = await connection.QueryAsync<ResultOrderDto>(dataSql, Parameters);

            return new PagedResultDto<ResultOrderDto>
            {
                Items = items.ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<OrderDetailsDto?> GetOrderDetailsAsync(long OrderNo)
        {
            var order = await _context.Orders
                .Include(o => o.CreatedByNavigation)
                .Include(o => o.ProductComponents)
                .Include(o => o.Distributions)
                    .ThenInclude(d => d.Bags)
                        .ThenInclude(b => b.BagComponents)
                            .ThenInclude(bc => bc.ProductComponent)
                .FirstOrDefaultAsync(o => o.OrderNo == OrderNo);


            if (order == null) return null;


            return new OrderDetailsDto
            {
                OrderNo = order.OrderNo,
                CustomerName = order.CustomerName,
                OrderName = order.OrderName,
                DeliveryDate = order.DeliveryDate,
                BagCapacity = order.BagCapacity,
                Status = order.Status,
                CreatedByName = order.CreatedByNavigation.FullName,
                CreatedAt = order.CreatedAt,

                Components = order.ProductComponents.Select(pc => new OrderComponentDetailDto
                {
                    ProductComponentId = pc.ProductComponentsId,
                    ComponentName = pc.ComponentName,
                    Multiplier = pc.Multiplier,
                    ComponentTime = pc.ComponentTime
                }).ToList(),

                Distributions = order.Distributions.Select(d => new OrderDistributionDetailDto
                {
                    DistributionId = d.DistributionId,
                    Color = d.Color,
                    BatchNo = d.BatchNo,
                    Size = d.Size,
                    PlannedQty = d.PlannedQty,
                    Bags = d.Bags.OrderBy(b => b.BagNo).Select(b => new OrderBagDetailDto
                    {
                        BagId = b.BagId,
                        BagNo = b.BagNo,
                        PlannedQty = b.PlannedQty,
                        ActualQty = b.ActualQty,
                        Status = b.Status,
                        DeviationNote = b.DeviationNote,
                        BagComponents = b.BagComponents.Select(bc => new OrderBagComponentDetailDto
                        {
                            BagComponentId = bc.BagComponentId,
                            ComponentName = bc.ProductComponent.ComponentName,
                            PlannedQty = bc.PlannedQty,
                            ActualQty = bc.ActualQty,
                            Status = bc.Status
                        }).ToList()
                    }).ToList()
                }).ToList()

            };
        }

        public async Task<(bool Success, string Message)> DeleteOrderAsync(long OrderNo, long DeletedByUserId)
        {
            var order = await _context.Orders
        .Include(o => o.ProductComponents)
        .Include(o => o.MlPredictions)
        .Include(o => o.Distributions)
            .ThenInclude(d => d.Bags)
                .ThenInclude(b => b.BagComponents)
        .FirstOrDefaultAsync(o => o.OrderNo == OrderNo);

            if(order == null)
            {
                return (false, "Sipariş bulunamadı.");
            }

            var allBags = order.Distributions.SelectMany(d => d.Bags).ToList();
            var BagsId = allBags.Select(b => b.BagId).ToList();
            var allBagComponents = allBags.SelectMany(b => b.BagComponents).ToList();

            var relatedLogs = await _context.Logs.Where(l => l.OrderId == OrderNo || (l.BagId != null && BagsId.Contains(l.BagId.Value))).ToListAsync();

            foreach ( var log in relatedLogs)
            {
                log.OrderId = null;
                log.BagId = null;
            }


            _context.BagComponents.RemoveRange(allBagComponents);
            _context.Bags.RemoveRange(allBags);
            _context.Distributions.RemoveRange(order.Distributions);
            _context.ProductComponents.RemoveRange(order.ProductComponents);
            _context.MlPredictions.RemoveRange(order.MlPredictions);
            _context.Orders.Remove(order);

            await _context.SaveChangesAsync();

            await _logsServices.AddLogAsync(
                "Danger",
                $"ORD-{OrderNo} ({order.OrderName}) siparişini ve ilişkili {allBags.Count} çuvalı sistemden sildi.", DeletedByUserId);

            return (true, $"ORD-{OrderNo} sipariş başarıyla silindi.");
        }

    }
}
