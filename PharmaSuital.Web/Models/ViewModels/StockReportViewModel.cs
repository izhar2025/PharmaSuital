using PharmaSuital.Models.Entities;

namespace PharmaSuital.Models.ViewModels
{
    // View model for Reports/Stock — replaces the old raw IEnumerable<Product> model, whose filters
    // and charts were entirely client-side mock data.
    public class StockReportViewModel
    {
        public PagedResult<Product> Products { get; set; }

        // Authoritative aggregates over the full filtered set, not just the current page.
        public int TotalProductCount { get; set; }
        public int TotalStockQuantity { get; set; }
        public decimal TotalStockValue { get; set; }
        public int LowStockCount { get; set; }

        public Dictionary<string, int> CategoryQuantities { get; set; } = new();
        public Dictionary<string, decimal> CategoryValues { get; set; } = new();
        public List<RestockRecommendationViewModel> RestockRecommendations { get; set; } = new();

        // Filter dropdown sources
        public IEnumerable<Location> Locations { get; set; } = new List<Location>();
        public List<string> Categories { get; set; } = new();

        // Current filter selections
        public int? LocationId { get; set; }
        public string Category { get; set; }
        public string Status { get; set; }
    }

    public class RestockRecommendationViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int CurrentStock { get; set; }
        public int ReorderLevel { get; set; }
        public int SafetyStock { get; set; }
        public int SuggestedOrderQty { get; set; }

        public string Urgency => CurrentStock == 0 ? "High" : CurrentStock <= SafetyStock ? "High" : "Medium";
    }
}
