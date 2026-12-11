namespace KnitFlow_Api.Dtos.PackagingDto
{
        public class CompleteComponentDto
        {
            public int ActualQty { get; set; }
            public string? DeviationNote { get; set; }
        }

        public class AdminUpdateBagDto
        {
            public string NewStatus { get; set; } = null!;
            public int? ActualQty { get; set; }
            public string? DeviationNote { get; set; }
        }   
}
