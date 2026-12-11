namespace KnitFlow_Api.Dtos.PackagingDto
{
    public class ResultBagDto
    {
        public long BagId { get; set; }
        public int BagNo { get; set; }
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = null!;
        public string? DeviationNote { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public List<ResultBagComponentDto> Components { get; set; } = new();
    }

    public class ResultBagComponentDto
    {
        public long BagComponentId { get; set; }
        public string ComponentName { get; set; } = null!;
        public int Multiplier { get; set; }
        public int PlannedQty { get; set; }
        public int? ActualQty { get; set; }
        public string Status { get; set; } = null!;
        public string? OperatorName { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
