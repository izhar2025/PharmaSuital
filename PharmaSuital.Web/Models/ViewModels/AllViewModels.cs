// ============================================================================
// 3. VIEW MODELS
// ============================================================================

using PharmaSuital.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace PharmaSuital.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [Display(Name = "Remember me?")]
        public bool RememberMe { get; set; }
    }

    public class RegisterViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(100)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(100)]
        public string LastName { get; set; }

        [Required]
        public string Role { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 6)]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Compare("Password")]
        public string ConfirmPassword { get; set; }
    }

    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public int ExpiringProductsCount { get; set; }
        public int TotalLocations { get; set; }
        public int TotalClients { get; set; }
        public decimal TodaysSales { get; set; }
        public decimal MonthSales { get; set; }
        public List<StockAlert> RecentAlerts { get; set; }
        public List<Sale> RecentSales { get; set; }
        public Dictionary<string, decimal> MonthlySalesData { get; set; }
    }

    public class ProductViewModel
    {
        public Product Product { get; set; }
        public List<ProductBatch> Batches { get; set; }
        public Dictionary<int, int> StockByLocation { get; set; }
        public int TotalStock { get; set; }
    }

    public class SaleViewModel
    {
        public Sale Sale { get; set; }
        public List<SaleItemViewModel> Items { get; set; }
        public IFormFile PrescriptionImage { get; set; }
    }

    public class SaleItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
        public int Quantity { get; set; }

        // Retained for display purposes only — the server always re-prices from Product.SellingPrice
        // in SaleService.CreateSaleAsync and never trusts a posted UnitPrice/TotalPrice.
        public decimal UnitPrice { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Discount cannot be negative.")]
        public decimal Discount { get; set; }

        public decimal TotalPrice { get; set; }
    }
}