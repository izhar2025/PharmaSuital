// ============================================================================
// 1. MODELS - ENTITIES
// ============================================================================

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace PharmaSuital.Models.Entities
{
    // User & Authentication Models
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; }

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; }

        [MaxLength(50)]
        public string Role { get; set; } // Admin, Pharmacist, StoreManager, WarehouseStaff

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastLoginAt { get; set; }

        // Navigation
        public virtual ICollection<Sale> Sales { get; set; }
        public virtual ICollection<StockTransfer> InitiatedTransfers { get; set; }
    }

    // Product Models
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string SKU { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; }

        [MaxLength(200)]
        public string GenericName { get; set; }

        [MaxLength(100)]
        public string Brand { get; set; }

        [Required]
        [MaxLength(50)]
        public string Category { get; set; } // Tablet, Syrup, Injectable, Capsule, etc.

        [MaxLength(100)]
        public string Manufacturer { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CostPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal SellingPrice { get; set; }

        public int ReorderLevel { get; set; } = 50;

        public int SafetyStock { get; set; } = 25;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public virtual ICollection<ProductBatch> Batches { get; set; }
        public virtual ICollection<Stock> Stocks { get; set; }
        public virtual ICollection<SaleItem> SaleItems { get; set; }
    }

    public class ProductBatch
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        [MaxLength(100)]
        public string BatchNumber { get; set; }

        [Required]
        public DateTime ManufactureDate { get; set; }

        [Required]
        public DateTime ExpiryDate { get; set; }

        public int InitialQuantity { get; set; }

        public int RemainingQuantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CostPrice { get; set; }

        public bool IsExpired => DateTime.UtcNow > ExpiryDate;

        public int DaysUntilExpiry => (ExpiryDate - DateTime.UtcNow).Days;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Concurrency token: prevents lost updates when two sales/transfers deduct
        // from the same batch at the same time.
        [Timestamp]
        public byte[] RowVersion { get; set; }

        // Navigation
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        public virtual ICollection<Stock> Stocks { get; set; }
    }

    // Location Models
    public class Location
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; }

        [Required]
        [MaxLength(50)]
        public string Type { get; set; } // Warehouse, Store

        [MaxLength(500)]
        public string Address { get; set; }

        [MaxLength(50)]
        public string City { get; set; }

        [MaxLength(20)]
        public string PostalCode { get; set; }

        [MaxLength(20)]
        public string Phone { get; set; }

        public int Capacity { get; set; } // Storage capacity

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ICollection<Stock> Stocks { get; set; }
        public virtual ICollection<StockTransfer> TransfersFrom { get; set; }
        public virtual ICollection<StockTransfer> TransfersTo { get; set; }
        public virtual ICollection<Sale> Sales { get; set; }
    }

    public class Stock
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int LocationId { get; set; }

        public int? BatchId { get; set; }

        public int Quantity { get; set; }

        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

        // Concurrency token: prevents lost updates when two sales/transfers/adjustments
        // deduct from the same stock row at the same time.
        [Timestamp]
        public byte[] RowVersion { get; set; }

        // Navigation
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        [ForeignKey("LocationId")]
        public virtual Location Location { get; set; }

        [ForeignKey("BatchId")]
        public virtual ProductBatch Batch { get; set; }
    }

    public class StockTransfer
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int FromLocationId { get; set; }

        [Required]
        public int ToLocationId { get; set; }

        public int Quantity { get; set; }

        [MaxLength(500)]
        public string Reason { get; set; }

        [MaxLength(50)]
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Completed

        [Required]
        public string InitiatedByUserId { get; set; }

        public string? ApprovedByUserId { get; set; }

        public DateTime InitiatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ApprovedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; }

        // Navigation
        [ForeignKey("ProductId")]
        public virtual Product? Product { get; set; }

        [ForeignKey("FromLocationId")]
        public virtual Location? FromLocation { get; set; }

        [ForeignKey("ToLocationId")]
        public virtual Location? ToLocation { get; set; }

        [ForeignKey("InitiatedByUserId")]
        public virtual ApplicationUser? InitiatedBy { get; set; }

        [ForeignKey("ApprovedByUserId")]
        public virtual ApplicationUser? ApprovedBy { get; set; }
    }

    // Client Models
    public class Client
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; }

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; }

        [MaxLength(100)]
        public string Email { get; set; }

        [Required]
        [MaxLength(20)]
        public string Phone { get; set; }

        [MaxLength(500)]
        public string Address { get; set; }

        public DateTime? DateOfBirth { get; set; }

        [MaxLength(10)]
        public string Gender { get; set; }

        // Referral Information
        public int? ReferredByClientId { get; set; }

        [MaxLength(200)]
        public string ReferredByName { get; set; } // If external referrer

        [MaxLength(200)]
        public string ReferredByType { get; set; } // Doctor, Client, Other

        // Medical Information (Optional - ensure HIPAA/privacy compliance)
        [MaxLength(1000)]
        public string MedicalNotes { get; set; }

        [MaxLength(500)]
        public string Allergies { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation
        [ForeignKey("ReferredByClientId")]
        public virtual Client ReferredBy { get; set; }

        public virtual ICollection<Client> Referrals { get; set; }
        public virtual ICollection<Sale> Sales { get; set; }
    }

    // Sales Models
    public class Sale
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string InvoiceNumber { get; set; }

        [Required]
        public int LocationId { get; set; }

        public int? ClientId { get; set; }

        [Required]
        public string SoldByUserId { get; set; }

        public DateTime SaleDate { get; set; } = DateTime.UtcNow;

        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TaxAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [MaxLength(50)]
        public string? PaymentMethod { get; set; } // Cash, Card, Insurance

        [MaxLength(100)]
        public string? PaymentReference { get; set; }

        // Prescription Information
        public bool HasPrescription { get; set; }

        [MaxLength(200)]
        public string? PrescriptionImagePath { get; set; }

        [MaxLength(1000)]
        public string? PrescriptionText { get; set; }

        [MaxLength(200)]
        public string? DoctorName { get; set; }

        [MaxLength(100)]
        public string? DoctorLicense { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public bool IsReturned { get; set; } = false;

        public DateTime? ReturnedAt { get; set; }

        public bool IsLoan { get; set; } = false;

        // Navigation
        public virtual LoanSale? LoanSale { get; set; }

        [ForeignKey("LocationId")]
        public virtual Location? Location { get; set; }

        [ForeignKey("ClientId")]
        public virtual Client? Client { get; set; }

        [ForeignKey("SoldByUserId")]
        public virtual ApplicationUser? SoldBy { get; set; }

        public virtual ICollection<SaleItem>? SaleItems { get; set; }
        public virtual SaleReturn? Return { get; set; }
    }

    public class SaleItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int SaleId { get; set; }

        [Required]
        public int ProductId { get; set; }

        public int? BatchId { get; set; }

        public int Quantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Discount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        // Navigation
        [ForeignKey("SaleId")]
        public virtual Sale Sale { get; set; }

        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        [ForeignKey("BatchId")]
        public virtual ProductBatch Batch { get; set; }
    }

    public class SaleReturn
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int SaleId { get; set; }

        public DateTime ReturnDate { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal RefundAmount { get; set; }

        [MaxLength(50)]
        public string RefundMethod { get; set; }

        public string ProcessedByUserId { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; }

        // Navigation
        [ForeignKey("SaleId")]
        public virtual Sale Sale { get; set; }

        [ForeignKey("ProcessedByUserId")]
        public virtual ApplicationUser ProcessedBy { get; set; }

        public virtual ICollection<SaleReturnItem> ReturnItems { get; set; }
    }

    public class SaleReturnItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int SaleReturnId { get; set; }

        [Required]
        public int SaleItemId { get; set; }

        public int QuantityReturned { get; set; }

        // Navigation
        [ForeignKey("SaleReturnId")]
        public virtual SaleReturn SaleReturn { get; set; }

        [ForeignKey("SaleItemId")]
        public virtual SaleItem SaleItem { get; set; }
    }

    // Loan/Credit Sale
    public class LoanSale
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int SaleId { get; set; }

        [Required]
        public int ClientId { get; set; } // Only for registered clients

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal RemainingAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? InterestRate { get; set; } // Optional interest %

        public DateTime LoanDate { get; set; } = DateTime.UtcNow;

        public DateTime? DueDate { get; set; }

        [MaxLength(50)]
        public string Status { get; set; } = "Active"; // Active, Paid, Overdue, Defaulted

        public int? NumberOfInstallments { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? InstallmentAmount { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; }

        public string ApprovedByUserId { get; set; }

        public DateTime? ApprovedAt { get; set; }

        // Navigation
        [ForeignKey("SaleId")]
        public virtual Sale Sale { get; set; }

        [ForeignKey("ClientId")]
        public virtual Client Client { get; set; }

        [ForeignKey("ApprovedByUserId")]
        public virtual ApplicationUser ApprovedBy { get; set; }

        public virtual ICollection<LoanPayment> Payments { get; set; }
    }

    // Loan Payment (Installments)
    public class LoanPayment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int LoanSaleId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

        [MaxLength(50)]
        public string PaymentMethod { get; set; } // Cash, Card, Transfer

        [MaxLength(100)]
        public string PaymentReference { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; }

        public string ReceivedByUserId { get; set; }

        // Navigation
        [ForeignKey("LoanSaleId")]
        public virtual LoanSale LoanSale { get; set; }

        [ForeignKey("ReceivedByUserId")]
        public virtual ApplicationUser ReceivedBy { get; set; }
    }

    // Alert & Notification Models
    public class StockAlert
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        public int LocationId { get; set; }

        [MaxLength(50)]
        public string AlertType { get; set; } // LowStock, OutOfStock, NearExpiry

        public int CurrentQuantity { get; set; }

        public int ThresholdQuantity { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool IsResolved { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ResolvedAt { get; set; }

        // Navigation
        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }

        [ForeignKey("LocationId")]
        public virtual Location Location { get; set; }
    }

    // Purchase Order Models (Optional - for future enhancement)
    public class PurchaseOrder
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string PONumber { get; set; }

        [Required]
        public int SupplierId { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public DateTime? ExpectedDeliveryDate { get; set; }

        [MaxLength(50)]
        public string Status { get; set; } // Draft, Sent, Received, Cancelled

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        public string CreatedByUserId { get; set; }

        [MaxLength(500)]
        public string Notes { get; set; }

        // Navigation
        [ForeignKey("CreatedByUserId")]
        public virtual ApplicationUser CreatedBy { get; set; }

        public virtual ICollection<PurchaseOrderItem> Items { get; set; }
    }

    public class PurchaseOrderItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PurchaseOrderId { get; set; }

        [Required]
        public int ProductId { get; set; }

        public int OrderedQuantity { get; set; }

        public int ReceivedQuantity { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        // Navigation
        [ForeignKey("PurchaseOrderId")]
        public virtual PurchaseOrder PurchaseOrder { get; set; }

        [ForeignKey("ProductId")]
        public virtual Product Product { get; set; }
    }
}
