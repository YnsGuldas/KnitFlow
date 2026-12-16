namespace KnitFlow_Api.Dtos.SettingsDto
{
    public class WorkshopSettingsDto
    {
        public int MachineCount { get; set; }
        public decimal DailyWorkHours { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class UpdateWorkshopSettingsDto
    {
        public int MachineCount { get; set; }
        public decimal DailyWorkHours { get; set; }
    }
}