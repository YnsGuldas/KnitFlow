namespace KnitFlow_UI.Models
{
    public class OrderListItemViewModel
    {
        public long OrderNo { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public DateTime DeliveryDate { get; set; }
        public int BagCapacity { get; set; }
        public string Status { get; set; } = string.Empty;

        public int ComponentCount { get; set; }
        public int KompleMinutes { get; set; }
        public int PlannedQty { get; set; }
        public int PackedQty { get; set; }
        public int TotalBags { get; set; }
        public int CompletedBags { get; set; }
    }

    public class OrdersListPageViewModel
    {
        public PagedResultViewModel<OrderListItemViewModel> Result { get; set; } = new();
        public string? Search { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string Status { get; set; } = "*";
    }

    public class CreateOrderViewModel
    {
        public string CustomerName { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public DateOnly DeliveryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(10));
        public int BagCapacity { get; set; } = 50;
        public long CreatedBy { get; set; }

        public List<CreateOrderComponentViewModel> Components { get; set; } = new();
        public List<CreateOrderDistributionViewModel> Distributions { get; set; } = new();
    }

    public class CreateOrderComponentViewModel
    {
        public string ComponentName { get; set; } = string.Empty;
        public int Multiplier { get; set; } = 1;
        public int ComponentTime { get; set; } = 10;
    }

    public class CreateOrderDistributionViewModel
    {
        public string Color { get; set; } = string.Empty;
        public int BatchNo { get; set; } = 1;
        public string Size { get; set; } = string.Empty;
        public int PlannedQty { get; set; }
    }

    public class OrderDetailViewModel
    {
        public long OrderNo { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public DateOnly DeliveryDate { get; set; }
        public int BagCapacity { get; set; }
        public string Status { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public List<OrderComponentDetailViewModel> Components { get; set; } = new();
        public List<OrderDistributionDetailViewModel> Distributions { get; set; } = new();
    }

    public class OrderComponentDetailViewModel
    {
        public long ProductComponentId { get; set; }
        public string ComponentName { get; set; } = string.Empty;
        public int Multiplier { get; set; }
        public int ComponentTime { get; set; }
    }

    public class OrderDistributionDetailViewModel
    {
        public long DistributionId { get; set; }
        public string Color { get; set; } = string.Empty;
        public int BatchNo { get; set; }
        public string Size { get; set; } = string.Empty;
        public int PlannedQty { get; set; }

        public List<OrderBagDetailViewModel> Bags { get; set; } = new();
    }

    public class OrderBagDetailViewModel
    {
        public long BagId { get; set; }
        public int BagNo { get; set; }
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? DeviationNote { get; set; }

        public List<OrderBagComponentDetailViewModel> BagComponents { get; set; } = new();
    }

    public class OrderBagComponentDetailViewModel
    {
        public long BagComponentId { get; set; }
        public string ComponentName { get; set; } = string.Empty;
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class OrderDetailPageViewModel
    {
        public OrderDetailViewModel Order { get; set; } = new();
        public ReportSummaryViewModel Summary { get; set; } = new();
        public WorkshopSettingsViewModel Settings { get; set; } = new();
    }

    public class AdminUpdateBagViewModel
    {
        public string NewStatus { get; set; } = string.Empty;
        public int? ActualQty { get; set; }
        public string? DeviationNote { get; set; }
    }
}
