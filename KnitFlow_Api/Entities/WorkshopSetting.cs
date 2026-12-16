namespace KnitFlow_Api.Entities;

public partial class WorkshopSetting
{
    public int SettingId { get; set; }
    public int MachineCount { get; set; }
    public decimal DailyWorkHours { get; set; }
    public DateTime UpdatedAt { get; set; }
}