namespace KnitFlow_UI.Models
{
    // API'den gelen tek bir log satırı
    public class LogItemViewModel
    {
        public long LogId { get; set; }
        public string UserFullName { get; set; } = string.Empty;
        public string LogType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public long? OrderId { get; set; }
        public long? BagId { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Loglar sayfasının hem listesini hem seçili filtrelerini taşıyan model
    public class LogsPageViewModel
    {
        public PagedResultViewModel<LogItemViewModel> Result { get; set; } = new();
        public string? Search { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string LogType { get; set; } = "Tümü";
    }
}
