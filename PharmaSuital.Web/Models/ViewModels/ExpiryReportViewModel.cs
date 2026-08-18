using PharmaSuital.Models.Entities;

namespace PharmaSuital.Models.ViewModels
{
    // View model for Reports/Expiry — replaces the old raw IEnumerable<ProductBatch> model, whose
    // filters and charts were entirely client-side mock data.
    public class ExpiryReportViewModel
    {
        public PagedResult<ProductBatch> Batches { get; set; }

        // Authoritative aggregates over the full filtered set, not just the current page.
        public int TotalExpiringCount { get; set; }
        public int CriticalCount { get; set; } // <= 7 days
        public int WarningCount { get; set; }  // 8-30 days

        public Dictionary<string, int> TimelineLabels { get; set; } = new();
        public Dictionary<string, int> CategoryExpiryCounts { get; set; } = new();
        public Dictionary<string, int> MonthlyForecast { get; set; } = new();

        public IEnumerable<Location> Locations { get; set; } = new List<Location>();
        public List<string> Categories { get; set; } = new();

        public int Days { get; set; }
        public int? LocationId { get; set; }
        public string Category { get; set; }
    }
}
