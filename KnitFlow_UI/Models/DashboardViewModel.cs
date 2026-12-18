namespace KnitFlow_UI.Models
{
    public class DashboardViewModel
    {
        public int ActiveOrderCount { get; set; }
        public int TodayPackedQty { get; set; }
        public int CompletedOrderCount { get; set; }
        public int ActiveOperatorCount { get; set; }
        public int TodayCompletedBags { get; set; }
        public double ShiftEfficiencyPercent { get; set; }

        public List<DashboardBagItemViewModel> RecentClosedBags { get; set; } = new();
        public List<DashboardBagItemViewModel> RecentDeviations { get; set; } = new();
        public List<DashboardDeadlineViewModel> UpcomingDeadlines { get; set; } = new();
        public List<DashboardLogViewModel> RecentLogs { get; set; } = new();
        public WorkshopSettingsViewModel Settings { get; set; } = new();
    }

    public class DashboardBagItemViewModel
    {
        public long BagId { get; set; }
        public long OrderNo { get; set; }
        public int BagNo { get; set; }
        public string VariantLabel { get; set; } = string.Empty;
        public int PlannedQty { get; set; }
        public int ActualQty { get; set; }
        public int Diff => ActualQty - PlannedQty;
        public string? DeviationNote { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class DashboardDeadlineViewModel
    {
        public long OrderNo { get; set; }
        public string CostomerName { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public DateOnly DeliveryDate { get; set; }
        public int DaysLeft { get; set; }
    }

    public class DashboardLogViewModel
    {
        public string UserFullName { get; set; } = string.Empty;
        public string LogType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}