namespace KnitFlow_UI.Models
{
    public class BannedIpViewModel
    {
        public long AttemptId { get; set; }
        public string IpAddress { get; set; } = string.Empty;
        public string? LastUserName { get; set; }
        public int FailedCount { get; set; }
        public DateTime LastAttemptAt { get; set; }
        public DateTime? BannedUntil { get; set; }
    }
}