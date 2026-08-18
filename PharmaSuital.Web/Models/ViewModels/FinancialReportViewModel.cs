using PharmaSuital.Models.Entities;

namespace PharmaSuital.Models.ViewModels
{
    // View model for the new Reports/Financial screen — revenue vs. cost-of-goods-sold and gross
    // margin over a date range, computed from SaleItems. Admin-only: margin/cost data is the most
    // sensitive figure in the app.
    public class FinancialReportViewModel
    {
        public decimal TotalRevenue { get; set; }
        public decimal TotalCogs { get; set; }
        public decimal GrossMargin => TotalRevenue - TotalCogs;
        public decimal MarginPercent => TotalRevenue == 0 ? 0 : GrossMargin / TotalRevenue;

        // Count of sale line items whose cost was estimated from Product.CostPrice because no batch
        // was recorded on the sale item (FEFO deduction fell through to general stock) — never
        // excluded from COGS, only flagged, since excluding them would understate COGS and overstate
        // margin.
        public int EstimatedCostLineCount { get; set; }

        public Dictionary<string, decimal> MonthlyRevenue { get; set; } = new();
        public Dictionary<string, decimal> MonthlyCogs { get; set; } = new();

        public IEnumerable<Location> Locations { get; set; } = new List<Location>();
        public string StartDate { get; set; }
        public string EndDate { get; set; }
        public int? LocationId { get; set; }
    }
}
