namespace KnitFlow_Api.Dtos.OrderDto
{
    public class OrderDetailsDto
    {
        public long OrderNo { get; set; }
        public string CustomerName { get; set; } = null!;
        public string OrderName { get; set; } = null!;
        public DateOnly DeliveryDate { get; set; }
        public int BagCapacity { get; set; }
        public string Status { get; set; } = null!;
        public string CreatedByName { get; set; } = null!;
        public DateTime CreatedAt { get; set; }

        public List<OrderComponentDetailDto> Components { get; set; } = new();
        public List<OrderDistributionDetailDto> Distributions { get; set; } = new();
    }

    public class OrderComponentDetailDto
    {
        public long ProductComponentId { get; set; }
        public string ComponentName { get; set; } = null!;
        public int Multiplier { get; set; }
        public int ComponentTime { get; set; }
    }

    public class OrderDistributionDetailDto
    {
        public long DistributionId { get; set; }
        public string Color { get; set; } = null!;
        public int BatchNo { get; set; }
        public string Size { get; set; } = null!;
        public int PlannedQty { get; set; }

        public List<OrderBagDetailDto> Bags { get; set; } = new();
    }

    public class OrderBagDetailDto
    {
        public long BagId { get; set; }
        public int BagNo { get; set; }
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = null!;
        public string? DeviationNote { get; set; }

        public List<OrderBagComponentDetailDto> BagComponents { get; set; } = new();
    }

    public class OrderBagComponentDetailDto
    {
        public long BagComponentId { get; set; }
        public string ComponentName { get; set; } = null!;
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = null!;
    }
}
