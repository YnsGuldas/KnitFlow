namespace KnitFlow_Api.Dtos.ReportDto
{
    public class ReportSummaryDto
    {
        public int ActiveOrderCount { get; set; }
        public int CompletedOrderCount { get; set; }

        public double EfficiencyPercent { get; set; }
        public double AvgTargetBagMinutes { get; set; }
        public double AvgActualBagMinutes { get; set; }

        public int MlEstimatedBagMinutes { get; set; }

        public long? MlRiskOrderNo { get; set; }
        public string? MlRiskOrderName { get; set; }
        public int MlDelayRiskDays { get; set; }
        public string MlRiskLabel { get; set; } = "Henüz tahmin yok";

        public decimal MlRemainingWorkHours { get; set; }
        public int RemainingBagCount { get; set; }

        public List<OrderBadgeDto> OrderBadges { get; set; } = new();
        public List<ChartPointDto> ProductionChart {  get; set; } = new();
        public List<ChartPointDto> OperatorChart { get; set; } = new();

    }

    public class OrderBadgeDto
    {
        public long OrderNo { get; set; }
        public string OrderName { get; set; } = null!;
        public int PackedQty { get; set; }
    }

    public class ChartPointDto
    {
        public string Label { get; set; } = null!;
        public int Value { get; set; }
        public List<string> Details {  get; set; } = new();
    }
}
