using KnitFlow_Api.Dtos.Common;

namespace KnitFlow_Api.Dtos.ReportDto
{
    public class DeviationPagedResultDto : PagedResultDto<DeviationReportDto>
    {
        public int AllCount { get; set; }
        public int UnderCount { get; set; }
        public int OverCount { get; set; }
    }

    public class DeviationReportDto
    {
        public long BagId { get; set; }
        public long OrderNo { get; set; }
        public string CustomerName { get; set; } = null!;
        public string OrderName { get; set; } = null!;
        public string VariantLabel { get; set; } = null!;
        public DateTime? CompletedAt { get; set; }
        public int PlannedQty { get; set; }
        public int PackedQty { get; set; }
        public int NetDiff { get; set; }
        public string? DeviationNote { get; set; }
    }
}
