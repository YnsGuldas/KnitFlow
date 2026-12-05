namespace KnitFlow_Api.Dtos.OrderDto
{
    public class ResultOrderDto
    {
        public long OrderNo { get; set; }
        public string COstomerName { get; set; } = null!;
        public string OrderName { get; set; } = null!; 
        public DateTime DeliveryDate { get; set; }
        public int BagCapacity { get; set; }
        public string Status { get; set; } = null!;

        public int ComponentsCount { get; set; }
        public int KompleMinutes { get; set; }
        public int PlannedQty { get; set; }
        public int PackedQty { get; set; }
        public int TotalBags { get; set; }
        public int CompletedBags { get; set; }
    }
}
