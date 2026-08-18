using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // ALERT SERVICE IMPLEMENTATION
    // ========================================================================
    public class AlertService : IAlertService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AlertService> _logger;

        public AlertService(ApplicationDbContext context, IConfiguration configuration, ILogger<AlertService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<IEnumerable<StockAlert>> GetActiveAlertsAsync()
        {
            return await _context.StockAlerts
                .Include(a => a.Product)
                .Include(a => a.Location)
                .Where(a => !a.IsResolved)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<StockAlert>> GetAlertsByTypeAsync(string alertType)
        {
            return await _context.StockAlerts
                .Include(a => a.Product)
                .Include(a => a.Location)
                .Where(a => !a.IsResolved && a.AlertType == alertType)
                .ToListAsync();
        }

        public async Task<bool> CreateAlertAsync(StockAlert alert)
        {
            try
            {
                alert.CreatedAt = DateTime.UtcNow;
                _context.StockAlerts.Add(alert);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create alert for Product {ProductId} at Location {LocationId}", alert.ProductId, alert.LocationId);
                return false;
            }
        }

        public async Task<bool> ResolveAlertAsync(int alertId)
        {
            try
            {
                var alert = await _context.StockAlerts.FindAsync(alertId);
                if (alert == null) return false;

                alert.IsResolved = true;
                alert.ResolvedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to resolve Alert {AlertId}", alertId);
                return false;
            }
        }

        public async Task GenerateStockAlertsAsync()
        {
            var products = await _context.Products
                .Include(p => p.Stocks)
                    .ThenInclude(s => s.Location)
                .Where(p => p.IsActive)
                .ToListAsync();

            foreach (var product in products)
            {
                foreach (var stock in product.Stocks)
                {
                    // Check for existing unresolved alert
                    var existingAlert = await _context.StockAlerts
                        .FirstOrDefaultAsync(a =>
                            a.ProductId == product.Id &&
                            a.LocationId == stock.LocationId &&
                            !a.IsResolved &&
                            (a.AlertType == "LowStock" || a.AlertType == "OutOfStock"));

                    if (stock.Quantity == 0 && existingAlert == null)
                    {
                        await CreateAlertAsync(new StockAlert
                        {
                            ProductId = product.Id,
                            LocationId = stock.LocationId,
                            AlertType = "OutOfStock",
                            CurrentQuantity = 0,
                            ThresholdQuantity = product.ReorderLevel
                        });
                    }
                    else if (stock.Quantity > 0 && stock.Quantity <= product.ReorderLevel && existingAlert == null)
                    {
                        await CreateAlertAsync(new StockAlert
                        {
                            ProductId = product.Id,
                            LocationId = stock.LocationId,
                            AlertType = "LowStock",
                            CurrentQuantity = stock.Quantity,
                            ThresholdQuantity = product.ReorderLevel
                        });
                    }
                    else if (stock.Quantity > product.ReorderLevel && existingAlert != null)
                    {
                        // Resolve alert if stock is replenished
                        await ResolveAlertAsync(existingAlert.Id);
                    }
                }
            }
        }

        public async Task GenerateExpiryAlertsAsync()
        {
            var expiryDays = _configuration.GetSection("AppSettings:ExpiryAlertDays").Get<int[]>() ?? new[] { 30, 60, 90 };

            foreach (var days in expiryDays)
            {
                var expiringBatches = await _context.ProductBatches
                    .Include(b => b.Product)
                    .Include(b => b.Stocks)
                    .Where(b => b.RemainingQuantity > 0 &&
                               b.ExpiryDate > DateTime.UtcNow &&
                               b.ExpiryDate <= DateTime.UtcNow.AddDays(days))
                    .ToListAsync();

                foreach (var batch in expiringBatches)
                {
                    foreach (var stock in batch.Stocks.Where(s => s.Quantity > 0))
                    {
                        var existingAlert = await _context.StockAlerts
                            .FirstOrDefaultAsync(a =>
                                a.ProductId == batch.ProductId &&
                                a.LocationId == stock.LocationId &&
                                a.AlertType == "NearExpiry" &&
                                a.ExpiryDate == batch.ExpiryDate &&
                                !a.IsResolved);

                        if (existingAlert == null)
                        {
                            await CreateAlertAsync(new StockAlert
                            {
                                ProductId = batch.ProductId,
                                LocationId = stock.LocationId,
                                AlertType = "NearExpiry",
                                CurrentQuantity = stock.Quantity,
                                ExpiryDate = batch.ExpiryDate
                            });
                        }
                    }
                }
            }
        }
    }
}
