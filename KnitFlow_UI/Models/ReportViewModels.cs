namespace KnitFlow_UI.Models
{
    // GET /api/Reports/summary yanıtı
    public class ReportSummaryViewModel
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

        public List<OrderBadgeViewModel> OrderBadges { get; set; } = new();
        public List<ChartPointViewModel> ProductionChart { get; set; } = new();
        public List<ChartPointViewModel> OperatorChart { get; set; } = new();
    }

    public class OrderBadgeViewModel
    {
        public long OrderNo { get; set; }
        public string OrderName { get; set; } = string.Empty;
        public int PackedQty { get; set; }
    }

    public class ChartPointViewModel
    {
        public string Label { get; set; } = string.Empty;
        public int Value { get; set; }
        public List<string> Details { get; set; } = new();
    }

    // GET /api/Reports/deviations satır modeli
    public class DeviationItemViewModel
    {
        public long BagId { get; set; }
        public long OrderNo { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public string VariantLabel { get; set; } = string.Empty;
        public DateTime? CompletedAt { get; set; }
        public int PlannedQty { get; set; }
        public int PackedQty { get; set; }
        public int NetDiff { get; set; }
        public string? DeviationNote { get; set; }
    }

    public class DeviationPagedResultViewModel : PagedResultViewModel<DeviationItemViewModel>
    {
        public int AllCount { get; set; }
        public int UnderCount { get; set; }
        public int OverCount { get; set; }
    }

    // Sipariş seçici alt panelinde listelenen sipariş özeti
    public class ReportOrderOptionViewModel
    {
        public long OrderNo { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int PlannedQty { get; set; }
        public int PackedQty { get; set; }
    }

    // Raporlar sayfasının ana ViewModel'i
    public class ReportsPageViewModel
    {
        public ReportSummaryViewModel Summary { get; set; } = new();
        public DeviationPagedResultViewModel Deviations { get; set; } = new();
        public List<ReportOrderOptionViewModel> OrderOptions { get; set; } = new();
        public WorkshopSettingsViewModel Settings { get; set; } = new();

        public string Period { get; set; } = "weekly";
        public long? SelectedOrderNo { get; set; }
        public string SelectedOrderLabel { get; set; } = "Tüm Siparişler (Aktif & Geçmiş)";

        public string? Search { get; set; }
        public string DiffType { get; set; } = "*";
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }

        // Dakikayı "5 sa 44 dk" şeklinde okunaklı yazıya çevirir
        public static string SureFormatla(double dakika)
        {
            if (dakika <= 0)
            {
                return "0 dk";
            }

            int toplam = (int)Math.Round(dakika);
            int saat = toplam / 60;
            int kalanDk = toplam % 60;

            if (saat == 0)
            {
                return $"{kalanDk} dk";
            }

            if (kalanDk == 0)
            {
                return $"{saat} sa";
            }

            return $"{saat} sa {kalanDk} dk";
        }

        // Toplam kalan saati atölyenin günlük çalışma saatine bölerek "7 gün 2 sa" şeklinde gösterir
        public static string IsYukuFormatla(decimal toplamSaat, decimal gunlukSaat)
        {
            if (toplamSaat <= 0)
            {
                return "0 sa";
            }

            if (gunlukSaat <= 0)
            {
                gunlukSaat = 23m;
            }

            int gun = (int)Math.Floor(toplamSaat / gunlukSaat);
            int kalanSaat = (int)Math.Round(toplamSaat - (gun * gunlukSaat));
            int yuvarlakGunSaat = (int)Math.Round(gunlukSaat);

            if (kalanSaat >= yuvarlakGunSaat)
            {
                gun++;
                kalanSaat = 0;
            }

            if (gun == 0)
            {
                return $"{toplamSaat:0.#} sa";
            }

            if (kalanSaat == 0)
            {
                return $"{gun} gün";
            }

            return $"{gun} gün {kalanSaat} sa";
        }
    }
}
