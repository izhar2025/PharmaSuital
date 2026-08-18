using PharmaSuital.Models.Entities;

namespace PharmaSuital.Models.ViewModels
{
    // View model for Reports/Sales — replaces the old raw IEnumerable<Sale> model, which had no
    // pagination and left every chart/filter on the view backed by hardcoded mock data.
    public class SalesReportViewModel
    {
        public PagedResult<Sale> Sales { get; set; }

        // Authoritative aggregates over the full filtered date range, not just the current page.
        public decimal TotalAmount { get; set; }
        public int TotalTransactions { get; set; }
        public int TotalReturns { get; set; }

        public List<string> TrendLabels { get; set; } = new();
        public List<decimal> TrendRevenue { get; set; } = new();
        public List<int> TrendTransactionCounts { get; set; } = new();

        public Dictionary<string, decimal> PaymentMethodTotals { get; set; } = new();
        public Dictionary<string, decimal> LocationTotals { get; set; } = new();
        public List<TopProductViewModel> TopProducts { get; set; } = new();

        // Filter dropdown sources
        public IEnumerable<Location> Locations { get; set; } = new List<Location>();
        public List<string> Categories { get; set; } = new();

        // Current filter selections, echoed back to the view for the form.
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public int? LocationId { get; set; }
        public string Category { get; set; }
    }

    public class TopProductViewModel
    {
        public string ProductName { get; set; }
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
    }
}
