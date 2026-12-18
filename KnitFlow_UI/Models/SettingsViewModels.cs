using System.Text.Json.Serialization;

namespace KnitFlow_UI.Models
{
    public class WorkshopSettingsViewModel
    {
        public int MachineCount { get; set; } = 8;
        public decimal DailyWorkHours { get; set; } = 23.0m;
        public DateTime UpdatedAt { get; set; }
    }

    public class MlRetrainResponseViewModel
    {
        [JsonPropertyName("training")]
        public MlTrainingResultViewModel? Training { get; set; }
    }

    public class MlTrainingResultViewModel
    {
        [JsonPropertyName("bag_metrics")]
        public MlBagMetricsViewModel? BagMetrics { get; set; }

        [JsonPropertyName("delay_risk_metrics")]
        public MlRiskMetricsViewModel? DelayRiskMetrics { get; set; }
    }

    public class MlBagMetricsViewModel
    {
        [JsonPropertyName("train_samples")]
        public int TrainSamples { get; set; }

        [JsonPropertyName("test_samples")]
        public int TestSamples { get; set; }

        [JsonPropertyName("mae_minutes")]
        public double MaeMinutes { get; set; }

        [JsonPropertyName("rmse_minutes")]
        public double RmseMinutes { get; set; }

        [JsonPropertyName("r2_score")]
        public double R2Score { get; set; }
    }

    public class MlRiskMetricsViewModel
    {
        [JsonPropertyName("train_samples")]
        public int TrainSamples { get; set; }

        [JsonPropertyName("test_samples")]
        public int TestSamples { get; set; }

        [JsonPropertyName("accuracy")]
        public double Accuracy { get; set; }

        [JsonPropertyName("f1_score")]
        public double F1Score { get; set; }
    }
}