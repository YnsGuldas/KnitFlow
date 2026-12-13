using KnitFlow_Api.Context;
using KnitFlow_Api.Dtos.ReportDto;
using Microsoft.EntityFrameworkCore;

namespace KnitFlow_Api.Services.ReportServices
{
    public class ReportService : IReportService
    {
        private readonly KnitFlowContext _context;
        public ReportService(KnitFlowContext context)
        {
            _context = context;
        }

        public async Task<DashboardDto> GetDashboardAsync()
        {
            var todayStartUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
            var todayDate = DateOnly.FromDateTime(DateTime.Today);

            var activeOrders = await _context.Orders.CountAsync(o => o.Status == "Bekliyor" || o.Status == "Üretimde");
            var completedOrders = await _context.Orders.CountAsync(o => o.Status == "Tamamlandı");
            var activeOperators = await _context.Users.CountAsync(u => u.IsActive && u.Role == "Operatör");
            var todayBags = await _context.Bags.Where(b => b.Status == "Tamamlandı" && b.CompletedAt >= todayStartUtc).ToListAsync();

            var todayCompletedBags = todayBags.Count;
            var todayPackedQty = todayBags.Sum(b => b.ActualQty ?? 0);

            var todayComponents = await _context.BagComponents.Include(bc => bc.ProductComponent).Where(bc => bc.Status == "Tamamlandı" && bc.StartedAt != null && bc.CompletedAt != null && bc.CompletedAt >= todayStartUtc).ToListAsync();


            double targetMinutes = todayComponents.Sum(bc => (bc.ActualQty ?? bc.PlannedQty) * bc.ProductComponent.ComponentTime);
            double actualMinutes = todayComponents.Sum(bc => (bc.CompletedAt!.Value - bc.StartedAt!.Value).TotalMinutes);
            double shiftEfficiency = actualMinutes > 0 ? Math.Round((targetMinutes / actualMinutes) * 100, 1) : 0;

            var closedBags = await _context.Bags
                .Include(b => b.Distribution)
                .Where(b => b.Status == "Tamamlandı")
                .OrderByDescending(b => b.CompletedAt)
                .Take(5)
                .ToListAsync();

            var recentClosedBags = closedBags.Select(b => new DashboardBagItemDto
            {
                BagId = b.BagId,
                OrderNo = b.Distribution.OrderId,
                BagNo = b.BagNo,
                VariantLabel = $"{b.Distribution.Color} / {b.Distribution.Size} (PRT-{b.Distribution.BatchNo:D2})",
                PlannedQty = b.PlannedQty,
                ActualQty = b.ActualQty ?? 0,
                DeviationNote = b.DeviationNote,
                CompletedAt = b.CompletedAt,
            }).ToList();

            var deviationBags = await _context.Bags
                .Include(b => b.Distribution)
                .Where(b => b.Status == "Tamamlandı" && b.ActualQty != null && b.ActualQty != b.PlannedQty)
                .OrderByDescending (b => b.CompletedAt)
                .Take(5)
                .ToListAsync();

            var recentDeviations = deviationBags.Select(b => new DashboardBagItemDto
            {
                BagId = b.BagId,
                OrderNo = b.Distribution.OrderId,
                BagNo = b.BagNo,
                VariantLabel = $"{b.Distribution.Color} / {b.Distribution.Size} (PRT-{b.Distribution.BatchNo:D2})",
                PlannedQty = b.PlannedQty,
                ActualQty = b.ActualQty ?? 0,
                DeviationNote = b.DeviationNote,
                CompletedAt = b.CompletedAt,
            }).ToList();

            var upcomingOrders = await _context.Orders
                .Where(o => o.Status != "Tamamlandı")
                .OrderBy(o => o.DeliveryDate)
                .Take(5)
                .ToListAsync();

            var upcomingDeadlines = upcomingOrders.Select(o => new DashboardDeadLineDto
            {
                OrderNo = o.OrderNo,
                CostomerName = o.CustomerName,
                OrderName = o.OrderName,
                DeliveryDate = o.DeliveryDate,
                DaysLeft = o.DeliveryDate.DayNumber - todayDate.DayNumber
            }).ToList();

            var recentLogs = await _context.Logs
                .Include(l => l.User)
                .OrderByDescending(l => l.CreatedAt)
                .Take(5)
                .Select(l => new DashboardLogDto
                {
                    UserFullName = l.User != null ? l.User.FullName : "Sistem",
                    LogType = l.LogType,
                    Message = l.Message,
                    CreatedAt = l.CreatedAt,
                }).ToListAsync();


            return new DashboardDto
            {
                ActiveOrderCount = activeOrders,
                TodayPackedQty = todayPackedQty,
                CompletedOrderCount = completedOrders,
                ActiveOperatorCount = activeOperators,
                TodayCompletedBags = todayCompletedBags,
                ShiftEfficiencyPercent = shiftEfficiency,
                RecentClosedBags = recentClosedBags,
                UpcomingDeadlines = upcomingDeadlines,
                RecentLogs = recentLogs,
                RecentDeviations = recentDeviations
            };


        }
    }
}
