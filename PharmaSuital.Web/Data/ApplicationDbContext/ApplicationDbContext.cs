// ============================================================================
// FIXED DATABASE CONTEXT - Relationship Configuration
// ============================================================================

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmaSuital.Models.Entities;

namespace PharmaSuital.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductBatch> ProductBatches { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<StockTransfer> StockTransfers { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Sale> Sales { get; set; }
        public DbSet<SaleItem> SaleItems { get; set; }
        public DbSet<SaleReturn> SaleReturns { get; set; }
        public DbSet<SaleReturnItem> SaleReturnItems { get; set; }
        public DbSet<LoanSale> LoanSales { get; set; }
        public DbSet<LoanPayment> LoanPayments { get; set; }
        public DbSet<StockAlert> StockAlerts { get; set; }
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
        public DbSet<PurchaseOrderItem> PurchaseOrderItems { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ================================================================
            // PRODUCT CONFIGURATION
            // ================================================================
            builder.Entity<Product>()
                .HasIndex(p => p.SKU)
                .IsUnique();

            builder.Entity<Product>()
                .Property(p => p.CostPrice)
                .HasPrecision(18, 2);

            builder.Entity<Product>()
                .Property(p => p.SellingPrice)
                .HasPrecision(18, 2);

            // ================================================================
            // SALE CONFIGURATION
            // ================================================================
            builder.Entity<Sale>()
                .HasIndex(s => s.InvoiceNumber)
                .IsUnique();

            builder.Entity<Sale>()
                .Property(s => s.SubTotal)
                .HasPrecision(18, 2);

            builder.Entity<Sale>()
                .Property(s => s.TaxAmount)
                .HasPrecision(18, 2);

            builder.Entity<Sale>()
                .Property(s => s.DiscountAmount)
                .HasPrecision(18, 2);

            builder.Entity<Sale>()
                .Property(s => s.TotalAmount)
                .HasPrecision(18, 2);

            // ================================================================
            // STOCK TRANSFER RELATIONSHIPS - FIX FOR THE ERROR
            // ================================================================

            // Configure FromLocation relationship
            builder.Entity<StockTransfer>()
                .HasOne(st => st.FromLocation)
                .WithMany(l => l.TransfersFrom)
                .HasForeignKey(st => st.FromLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure ToLocation relationship
            builder.Entity<StockTransfer>()
                .HasOne(st => st.ToLocation)
                .WithMany(l => l.TransfersTo)
                .HasForeignKey(st => st.ToLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure InitiatedBy relationship - THIS IS THE FIX
            builder.Entity<StockTransfer>()
                .HasOne(st => st.InitiatedBy)
                .WithMany(u => u.InitiatedTransfers)
                .HasForeignKey(st => st.InitiatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure ApprovedBy relationship - THIS IS THE FIX
            builder.Entity<StockTransfer>()
                .HasOne(st => st.ApprovedBy)
                .WithMany() // No navigation property on ApplicationUser for approved transfers
                .HasForeignKey(st => st.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ================================================================
            // SALE RELATIONSHIPS
            // ================================================================

            // Configure SoldBy relationship
            builder.Entity<Sale>()
                .HasOne(s => s.SoldBy)
                .WithMany(u => u.Sales)
                .HasForeignKey(s => s.SoldByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Sale>()
                .HasOne(s => s.Return)
                .WithOne(sr => sr.Sale)
                .HasForeignKey<SaleReturn>(sr => sr.SaleId)
                .OnDelete(DeleteBehavior.Restrict);


            // ================================================================
            // CLIENT SELF-REFERENCING RELATIONSHIP
            // ================================================================
            builder.Entity<Client>()
                .HasOne(c => c.ReferredBy)
                .WithMany(c => c.Referrals)
                .HasForeignKey(c => c.ReferredByClientId)
                .OnDelete(DeleteBehavior.Restrict);

            // ================================================================
            // SALE RETURN RELATIONSHIP
            // ================================================================
            builder.Entity<SaleReturn>()
                .HasOne(sr => sr.ProcessedBy)
                .WithMany() // No navigation property on ApplicationUser
                .HasForeignKey(sr => sr.ProcessedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ================================================================
            // PURCHASE ORDER RELATIONSHIP
            // ================================================================
            builder.Entity<PurchaseOrder>()
                .HasOne(po => po.CreatedBy)
                .WithMany() // No navigation property on ApplicationUser
                .HasForeignKey(po => po.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ================================================================
            // SALE RETURN ITEM RELATIONSHIPS - FIX MULTIPLE CASCADE PATH
            // ================================================================

            builder.Entity<SaleReturnItem>()
                .HasOne(sri => sri.SaleReturn)
                .WithMany(sr => sr.ReturnItems)
                .HasForeignKey(sri => sri.SaleReturnId)
                .OnDelete(DeleteBehavior.Restrict); // or NoAction

            builder.Entity<SaleReturnItem>()
                .HasOne(sri => sri.SaleItem)
                .WithMany()
                .HasForeignKey(sri => sri.SaleItemId)
                .OnDelete(DeleteBehavior.Restrict); // or NoAction

            // LoanSale configuration
            builder.Entity<LoanSale>()
                .HasOne(ls => ls.Sale)
                .WithOne(s => s.LoanSale)
                .HasForeignKey<LoanSale>(ls => ls.SaleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LoanSale>()
                .HasOne(ls => ls.Client)
                .WithMany()
                .HasForeignKey(ls => ls.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<LoanSale>()
                .HasOne(ls => ls.ApprovedBy)
                .WithMany()
                .HasForeignKey(ls => ls.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // LoanPayment configuration
            builder.Entity<LoanPayment>()
                .HasOne(lp => lp.ReceivedBy)
                .WithMany()
                .HasForeignKey(lp => lp.ReceivedByUserId)
                .OnDelete(DeleteBehavior.Restrict);


            // ================================================================
            // DECIMAL PRECISION FOR OTHER ENTITIES
            // ================================================================
            builder.Entity<ProductBatch>()
                .Property(pb => pb.CostPrice)
                .HasPrecision(18, 2);

            builder.Entity<SaleItem>()
                .Property(si => si.UnitPrice)
                .HasPrecision(18, 2);

            builder.Entity<SaleItem>()
                .Property(si => si.Discount)
                .HasPrecision(18, 2);

            builder.Entity<SaleItem>()
                .Property(si => si.TotalPrice)
                .HasPrecision(18, 2);

            builder.Entity<SaleReturn>()
                .Property(sr => sr.RefundAmount)
                .HasPrecision(18, 2);

            builder.Entity<PurchaseOrder>()
                .Property(po => po.TotalAmount)
                .HasPrecision(18, 2);

            builder.Entity<PurchaseOrderItem>()
                .Property(poi => poi.UnitPrice)
                .HasPrecision(18, 2);

            builder.Entity<PurchaseOrderItem>()
                .Property(poi => poi.TotalPrice)
                .HasPrecision(18, 2);
        }
    }
}
