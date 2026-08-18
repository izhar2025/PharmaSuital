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

    // ------------------------------------------------------------------------
    // Action-specific create/edit view models. These replace binding raw EF
    // entities directly to controller actions, which let a client post/overwrite
    // server-only fields (CreatedAt, IsActive, navigation collections, etc.) —
    // only the fields listed here are ever accepted from a form submission.
    // ------------------------------------------------------------------------

    public class ProductCreateEditViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string SKU { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; }

        [MaxLength(200)]
        public string GenericName { get; set; }

        [MaxLength(100)]
        public string Brand { get; set; }

        [Required, MaxLength(50)]
        public string Category { get; set; }

        [MaxLength(100)]
        public string Manufacturer { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        [Range(0, double.MaxValue)]
        public decimal CostPrice { get; set; }

        [Range(0, double.MaxValue)]
        public decimal SellingPrice { get; set; }

        public int ReorderLevel { get; set; } = 50;
        public int SafetyStock { get; set; } = 25;
        public bool IsActive { get; set; } = true;
    }

    public class ClientCreateEditViewModel
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string FirstName { get; set; }

        [Required, MaxLength(100)]
        public string LastName { get; set; }

        [MaxLength(100), EmailAddress]
        public string Email { get; set; }

        [Required, MaxLength(20)]
        public string Phone { get; set; }

        [MaxLength(500)]
        public string Address { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [MaxLength(10)]
        public string Gender { get; set; }

        public int? ReferredByClientId { get; set; }

        [MaxLength(200)]
        public string ReferredByName { get; set; }

        [MaxLength(200)]
        public string ReferredByType { get; set; }

        [MaxLength(1000)]
        public string MedicalNotes { get; set; }

        [MaxLength(500)]
        public string Allergies { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class SaleCreateViewModel
    {
        [Required]
        public int LocationId { get; set; }

        public int? ClientId { get; set; }

        [MaxLength(50)]
        public string PaymentMethod { get; set; }

        [MaxLength(100)]
        public string PaymentReference { get; set; }

        // A deliberate order-level discount is a legitimate user input, but SaleService
        // re-validates it falls within [0, SubTotal] rather than trusting it outright.
        [Range(0, double.MaxValue)]
        public decimal DiscountAmount { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; }

        [MaxLength(1000)]
        public string PrescriptionText { get; set; }

        [MaxLength(200)]
        public string DoctorName { get; set; }

        [MaxLength(100)]
        public string DoctorLicense { get; set; }

        public Sale ToSaleEntity() => new Sale
        {
            LocationId = LocationId,
            ClientId = ClientId,
            PaymentMethod = PaymentMethod,
            PaymentReference = PaymentReference,
            DiscountAmount = DiscountAmount,
            Notes = Notes,
            PrescriptionText = PrescriptionText,
            DoctorName = DoctorName,
            DoctorLicense = DoctorLicense
        };
    }

    public class StockTransferCreateViewModel
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public int FromLocationId { get; set; }

        [Required]
        public int ToLocationId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
        public int Quantity { get; set; }

        [MaxLength(500)]
        public string Reason { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; }
    }

    public class UserEditViewModel
    {
        [Required, MaxLength(100)]
        public string FirstName { get; set; }

        [Required, MaxLength(100)]
        public string LastName { get; set; }

        [Required, EmailAddress]
        public string Email { get; set; }

        public string PhoneNumber { get; set; }

        [Required]
        public string Role { get; set; }

        public bool IsActive { get; set; } = true;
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