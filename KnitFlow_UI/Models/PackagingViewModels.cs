namespace KnitFlow_UI.Models
{
    public class PackagingBagViewModel
    {
        public long BagId { get; set; }
        public int BagNo { get; set; }
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? DeviationNote { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }

        public List<PackagingBagComponentViewModel> Components { get; set; } = new();
    }

    public class PackagingBagComponentViewModel
    {
        public long BagComponentId { get; set; }
        public string ComponentName { get; set; } = string.Empty;
        public int Multiplier { get; set; }
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? OperatorName { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class CompleteComponentViewModel
    {
        public int ActualQty { get; set; }
        public string? DeviationNote { get; set; }
    }

    public class PackagingBagsPageViewModel
    {
        public OrderDetailViewModel Order { get; set; } = new();
        public OrderDistributionDetailViewModel Distribution { get; set; } = new();
        public List<PackagingBagViewModel> Bags { get; set; } = new();
    }
}