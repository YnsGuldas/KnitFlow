using Dapper;
using KnitFlow_Api.Context;
using KnitFlow_Api.Dtos.ReportDto;
using Microsoft.EntityFrameworkCore;

namespace KnitFlow_Api.Services.ReportServices
{
    public class ReportService : IReportService
    {
        private readonly KnitFlowContext _context;
        private readonly DepperContext _depperContext;
        public ReportService(KnitFlowContext context, DepperContext depperContext)
        {
            _context = context;
            _depperContext = depperContext;
        }

        public async Task<DashboardDto> GetDashboardAsync()
        {
            var todayStartUtc = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
            var todayDate = DateOnly.FromDateTime(DateTime.Today);

            var activeOrders = await _context.Orders.CountAsync(o => o.Status == "Bekliyor" || o.Status == "Üretimde");
            var completedOrders = await _context.Orders.CountAsync(o => o.Status == "Tamamlandı");
            var activeOperators = await _context.Users.CountAsync(u => u.IsActive && u.Role == "Operatör");
            var todayBags = await _context.Bags
                .Include(b => b.Distribution)
                    .ThenInclude(d => d.Order)
                        .ThenInclude(o => o.ProductComponents)
                .Where(b => b.Status == "Tamamlandı" && b.CompletedAt >= todayStartUtc)
                .ToListAsync();

            var todayCompletedBags = todayBags.Count;
            var todayPackedQty = todayBags.Sum(b => b.ActualQty ?? 0);

            var ayar = await _context.WorkshopSettings.OrderBy(s => s.SettingId).FirstOrDefaultAsync();
            double makineSayisi = ayar != null ? ayar.MachineCount : 8;

            double hedefDakika = 0;
            double gercekDakika = 0;

            foreach (var cuval in todayBags)
            {
                if (cuval.StartedAt == null || cuval.CompletedAt == null)
                    continue;

                double kompleDk = cuval.Distribution.Order.ProductComponents
                    .Sum(pc => pc.Multiplier * pc.ComponentTime);

                int adet = cuval.ActualQty ?? cuval.PlannedQty;

                hedefDakika += (adet * kompleDk) / makineSayisi;
                gercekDakika += (cuval.CompletedAt.Value - cuval.StartedAt.Value).TotalMinutes;
            }

            double shiftEfficiency = gercekDakika > 0 ? Math.Round((hedefDakika / gercekDakika) * 100, 1) : 0;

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
                .OrderByDescending(b => b.CompletedAt)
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

        public async Task<ReportSummaryDto> GetReportSummaryAsync(string period = "weekly", long? orderNo = null)
        {
            DateTime? minDate = period switch
            {
                "weekly" => DateTime.UtcNow.AddDays(-7),
                "monthly" => DateTime.UtcNow.AddDays(-30),
                _ => null
            };

            var activeOrderCount = await _context.Orders.CountAsync(o => o.Status != "Tamamlandı");
            var completedOrderCount = await _context.Orders.CountAsync(o => o.Status == "Tamamlandı");
            var remainingBagCount = await _context.Bags.CountAsync(b => b.Status != "Tamamlandı" && (!orderNo.HasValue || b.Distribution.OrderId == orderNo.Value));

            var bagQuery = _context.Bags
                .Include(b => b.Distribution)
                    .ThenInclude(d => d.Order)
                        .ThenInclude(o => o.ProductComponents)
                .Include(b => b.CompletedByNavigation)
                .Where(b => b.Status == "Tamamlandı" && b.CompletedAt != null);

            if (minDate.HasValue)
            {
                bagQuery = bagQuery.Where(b => b.CompletedAt >= minDate.Value);
            }

            if (orderNo.HasValue)
            {
                bagQuery = bagQuery.Where(b => b.Distribution.OrderId == orderNo.Value);
            }

            var completedBags = await bagQuery.ToListAsync();

            var ayar = await _context.WorkshopSettings.OrderBy(s => s.SettingId).FirstOrDefaultAsync();
            double makineSayisi = ayar != null ? ayar.MachineCount : 8;

            double targetMin = 0;
            double actualMin = 0;
            int timedCount = 0;

            foreach (var cuval in completedBags)
            {
                if (cuval.StartedAt == null || cuval.CompletedAt == null)
                    continue;

                double kompleDk = cuval.Distribution.Order.ProductComponents
                    .Sum(pc => pc.Multiplier * pc.ComponentTime);

                int adet = cuval.ActualQty ?? cuval.PlannedQty;

                targetMin += (adet * kompleDk) / makineSayisi;
                actualMin += (cuval.CompletedAt.Value - cuval.StartedAt.Value).TotalMinutes;
                timedCount++;
            }

            double efficiency = actualMin > 0 ? Math.Round((targetMin / actualMin) * 100, 1) : 0;
            double avgTargetBagMin = timedCount > 0 ? Math.Round(targetMin / timedCount, 1) : 0;
            double avgActualBagMin = timedCount > 0 ? Math.Round(actualMin / timedCount, 1) : 0;

            var mlQuery = _context.MlPredictions.Include(p => p.Order).AsQueryable();
            if (orderNo.HasValue)
            {
                mlQuery = mlQuery.Where(p => p.OrderId == orderNo.Value);
            }
            else
            {
                mlQuery = mlQuery.Where(p => p.Order.Status != "Tamamlandı");
            }

            var allPreds = await mlQuery.ToListAsync();
            var latesPreds = allPreds
                .GroupBy(p => p.OrderId)
                .Select(g => g.OrderByDescending(p => p.PredictedAt).First())
                .ToList();

            int mlAvgBagMin = latesPreds.Count > 0 ? (int)Math.Round(latesPreds.Average(p => p.EstimatedBagMinutes)) : 0;
            decimal mlRemainingHours = latesPreds.Sum(p => p.RemainingWorkHours);

            var riskOrder = latesPreds.Where(p => p.DelayRiskDays > 0).OrderByDescending(p => p.DelayRiskDays).FirstOrDefault();
            string mlRiskLabel = latesPreds.Count == 0 ? "Henüz tahmin yok" : riskOrder != null ? $"+{riskOrder.DelayRiskDays} gün gecikme riski" : "Zamanında";

            var orderBadges = completedBags.GroupBy(b => new { b.Distribution.OrderId, b.Distribution.Order.OrderName }).Select(g => new OrderBadgeDto
            {
                OrderNo = g.Key.OrderId,
                OrderName = g.Key.OrderName,
                PackedQty = g.Sum(b => b.ActualQty ?? 0)
            }).OrderByDescending(x => x.PackedQty).ToList();

            List<ChartPointDto> productionChart;

            if (period == "all")
            {
                productionChart = completedBags.GroupBy(b => new { b.CompletedAt!.Value.ToLocalTime().Year, b.CompletedAt!.Value.ToLocalTime().Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                    .Select(g => new ChartPointDto
                    {
                        Label = $"{g.Key.Month:D2}.{g.Key.Year}",
                        Value = g.Sum(b => b.ActualQty ?? 0),
                        Details = BuildOrderDetails(g)
                    }).ToList();
            }
            else if (period == "monthly")
            {
                productionChart = completedBags
                    .GroupBy(b => (b.CompletedAt!.Value.ToLocalTime().Day - 1) / 7 + 1)
                    .OrderBy(g => g.Key)
                    .Select(g => new ChartPointDto
                    {
                        Label = $"{g.Key}. Hafta",
                        Value = g.Sum(b => b.ActualQty ?? 0),
                        Details = BuildOrderDetails(g)
                    }).ToList();
            }else
            {
                productionChart = completedBags
                    .GroupBy(b => b.CompletedAt!.Value.ToLocalTime().Date)
                    .OrderBy(g => g.Key)
                    .Select(g => new ChartPointDto
                    {
                        Label = g.Key.ToString("dd.MM"),
                        Value = g.Sum(b => b.ActualQty ?? 0),
                        Details = BuildOrderDetails(g)
                    }).ToList();
            }

            var operatorChart = completedBags
                .GroupBy(b => b.CompletedByNavigation?.FullName ?? "Bilinmiyor")
                .Select(g => new ChartPointDto
                {
                    Label = g.Key,
                    Value = g.Sum(b => b.ActualQty ?? 0),
                    Details = BuildOrderDetails(g)
                }).OrderByDescending(x => x.Value).ToList();



            return new ReportSummaryDto
            {
                ActiveOrderCount = activeOrderCount,
                CompletedOrderCount = completedOrderCount,
                EfficiencyPercent = efficiency,
                AvgTargetBagMinutes = avgTargetBagMin,
                AvgActualBagMinutes = avgActualBagMin,
                MlEstimatedBagMinutes = mlAvgBagMin,
                MlRiskOrderNo = riskOrder?.OrderId,
                MlRiskOrderName = riskOrder?.Order.OrderName,
                MlDelayRiskDays = riskOrder?.DelayRiskDays ?? 0,
                MlRiskLabel = mlRiskLabel,
                MlRemainingWorkHours = mlRemainingHours,
                RemainingBagCount = remainingBagCount,
                OrderBadges = orderBadges,
                ProductionChart = productionChart,
                OperatorChart = operatorChart
            };
        }

        public async Task<DeviationPagedResultDto> GetDeviationsAsync(
            string? search,
            string? diffType,
            DateTime? startDate,
            DateTime? endDate,
            long? orderNo,
            int page = 1,
            int pageSize = 7)
        {
            if(page < 1) page = 1;
            if(pageSize < 1) pageSize = 7;

            var baseWhereSql = """ WHERE b."Status" = 'Tamamlandı' AND b."ActualQty" IS NOT NULL AND b."ActualQty" <> b."PlannedQty" """;

            var parameters = new DynamicParameters();

            if (orderNo.HasValue)
            {
                baseWhereSql += """ AND o."OrderNo" = @OrderNo """;
                parameters.Add("OrderNo", orderNo.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                baseWhereSql += """
                    AND ('ORD-' || o."OrderNo"::text ILIKE @Search
                    OR o."CustomerName" ILIKE @Search
                    OR o."OrderName" ILIKE @Search
                    OR d."Color" ILIKE @Search
                    OR d."Size" ILIKE @Search)
                    """;
                parameters.Add("Search", $"%{search.Trim()}%");
            }

            if (startDate.HasValue)
            {
                baseWhereSql += """ AND b."CompletedAt" >= @StartDate """;
                parameters.Add("StartDate", DateTime.SpecifyKind(startDate.Value.Date,DateTimeKind.Utc));
            }

            if (endDate.HasValue)
            {
                baseWhereSql += """ AND b."CompletedAt" < @EndDate """;
                parameters.Add("EndDate",DateTime.SpecifyKind(endDate.Value.Date.AddDays(1),DateTimeKind.Utc));
            }

            var filteredWhereSql = baseWhereSql;
            if(diffType == "Eksik")
            {
                filteredWhereSql += """ AND b."ActualQty" < b."PlannedQty" """;
            }else if (diffType == "Fazla")
            {
                filteredWhereSql += """ AND b."ActualQty" > b."PlannedQty" """;
            }

            var fromSql = """
              FROM "Bags" b
              JOIN "Distribution" d ON d."DistributionId" = b."DistributionId"
              JOIN "Orders" o ON o."OrderNo" = d."OrderId"
              """;

            var pillCountSql = $"""
             SELECT
            COUNT(*) AS "AllCount",
            COUNT(*) FILTER (WHERE b."ActualQty" < b."PlannedQty") AS "UnderCount",
            COUNT(*) FILTER (WHERE b."ActualQty" > b."PlannedQty") AS "OverCount"
        {fromSql}
        {baseWhereSql}
        """;

            var counrSql = $"SELECT COUNT(*) {fromSql} {filteredWhereSql}";

            var dataSql = $"""
            SELECT
            b."BagId",
            o."OrderNo",
            o."CustomerName",
            o."OrderName",
            d."Color" || ' / ' || d."Size" AS "VariantLabel",
            b."CompletedAt",
            b."PlannedQty",
            b."ActualQty" AS "PackedQty",
            (b."ActualQty" - b."PlannedQty") AS "NetDiff",
            b."DeviationNote"
        {fromSql}
        {filteredWhereSql}
        ORDER BY b."CompletedAt" DESC
        LIMIT @PageSize OFFSET @Offset
        """;

            parameters.Add("PageSize", pageSize);
            parameters.Add("Offset", (page - 1) * pageSize);

            using var connection = _depperContext.CreateConnection();
            var pills = await connection.QueryFirstAsync<PillCounts>(pillCountSql, parameters);
            var totalCount = await connection.ExecuteScalarAsync<int>(counrSql, parameters);
            var items = await connection.QueryAsync<DeviationReportDto>(dataSql, parameters);

            return new DeviationPagedResultDto
            {
                Items = items.ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                AllCount = pills.AllCount,
                UnderCount = pills.UnderCount,
                OverCount = pills.OverCount
            };


        }
        private class PillCounts
        {
            public int AllCount { get; set; }
            public int UnderCount { get; set; }
            public int OverCount { get; set; }
        }

        private static List<string> BuildOrderDetails(IEnumerable<KnitFlow_Api.Entities.Bag> bags)
        {
            return bags
                .GroupBy(b => new { b.Distribution.OrderId, b.Distribution.Order.OrderName })
                .Select(og => $"• ORD-{og.Key.OrderId} {og.Key.OrderName}: {og.Sum(b => b.ActualQty ?? 0)} ad")
                .ToList();
        }

    }
}