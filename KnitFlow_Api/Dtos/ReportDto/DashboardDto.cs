namespace KnitFlow_Api.Dtos.ReportDto
{
    public class DashboardDto
    {
        public int ActiveOrderCount { get; set; }
        public int TodayPackedQty { get; set; }
        public int CompletedOrderCount { get; set; }
        public int ActiveOperatorCount { get; set; }
        public int TodayCompletedBags { get; set; }
        public double ShiftEfficiencyPercent  { get; set; }

        public List<DashboardBagItemDto> RecentClosedBags { get; set; } = new();
        public List<DashboardBagItemDto> RecentDeviations { get; set; } = new();
        public List<DashboardDeadLineDto> UpcomingDeadlines { get; set; } = new();
        public List<DashboardLogDto> RecentLogs { get; set; } = new();
    }

    public class DashboardBagItemDto 
    {
        public long BagId { get; set; }
        public long OrderNo { get; set; }
        public int BagNo { get; set; }
        public string VariantLabel { get; set; } = null!;
        public int PlannedQty { get; set; }
        public int ActualQty { get; set; }
        public int Diff => ActualQty - PlannedQty;
        public string? DeviationNote { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class DashboardDeadLineDto
    {
        public long OrderNo { get; set; }
        public string CostomerName { get; set; }
        public string OrderName { get; set; }
        public DateOnly DeliveryDate { get; set; }
        public int DaysLeft { get; set; }
    }

    public class DashboardLogDto
    {
        public string UserFullName { get; set; } = null!;
        public string LogType { get; set; } = null!;
        public string Message { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
