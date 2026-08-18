using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // STOCK SERVICE IMPLEMENTATION
    // ========================================================================
    public class StockService : IStockService
    {
        private readonly ApplicationDbContext _context;
        private readonly IAlertService _alertService;
        private readonly ILogger<StockService> _logger;

        public StockService(ApplicationDbContext context, IAlertService alertService, ILogger<StockService> logger)
        {
            _context = context;
            _alertService = alertService;
            _logger = logger;
        }

        public async Task<Stock> GetStockAsync(int productId, int locationId)
        {
            return await _context.Stocks
                .Include(s => s.Product)
                .Include(s => s.Location)
                .Include(s => s.Batch)
                .FirstOrDefaultAsync(s => s.ProductId == productId && s.LocationId == locationId);
        }

        public async Task<IEnumerable<Stock>> GetStocksByLocationAsync(int locationId)
        {
            return await _context.Stocks
                .Include(s => s.Product)
                .Include(s => s.Batch)
                .Where(s => s.LocationId == locationId)
                .ToListAsync();
        }

        public async Task<IEnumerable<Stock>> GetStocksByProductAsync(int productId)
        {
            return await _context.Stocks
                .Include(s => s.Location)
                .Include(s => s.Batch)
                .Where(s => s.ProductId == productId)
                .ToListAsync();
        }

        public async Task<int> GetTotalStockByProductAsync(int productId)
        {
            return await _context.Stocks
                .Where(s => s.ProductId == productId)
                .SumAsync(s => s.Quantity);
        }

        public async Task<bool> AddStockAsync(Stock stock)
        {
            try
            {
                var existingStock = await GetStockAsync(stock.ProductId, stock.LocationId);

                if (existingStock != null)
                {
                    existingStock.Quantity += stock.Quantity;
                    existingStock.LastUpdated = DateTime.UtcNow;
                }
                else
                {
                    stock.LastUpdated = DateTime.UtcNow;
                    _context.Stocks.Add(stock);
                }

                await _context.SaveChangesAsync();
                await CheckAndCreateAlertsAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict adding stock for Product {ProductId} at Location {LocationId}", stock.ProductId, stock.LocationId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add stock for Product {ProductId} at Location {LocationId}", stock.ProductId, stock.LocationId);
                return false;
            }
        }

        public async Task<bool> UpdateStockAsync(Stock stock)
        {
            try
            {
                stock.LastUpdated = DateTime.UtcNow;
                _context.Stocks.Update(stock);
                await _context.SaveChangesAsync();
                await CheckAndCreateAlertsAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict updating Stock {StockId}", stock.Id);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update Stock {StockId}", stock.Id);
                return false;
            }
        }

        public async Task<bool> AdjustStockAsync(int productId, int locationId, int quantity, string reason)
        {
            try
            {
                var stock = await GetStockAsync(productId, locationId);
                if (stock == null)
                {
                    stock = new Stock
                    {
                        ProductId = productId,
                        LocationId = locationId,
                        Quantity = quantity,
                        LastUpdated = DateTime.UtcNow
                    };
                    _context.Stocks.Add(stock);
                }
                else
                {
                    stock.Quantity += quantity;
                    stock.LastUpdated = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();
                await CheckAndCreateAlertsAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict adjusting stock for Product {ProductId} at Location {LocationId}", productId, locationId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to adjust stock for Product {ProductId} at Location {LocationId}, Reason: {Reason}", productId, locationId, reason);
                return false;
            }
        }

        public async Task<bool> DeductStockAsync(int productId, int locationId, int quantity, int? batchId = null)
        {
            try
            {
                if (batchId.HasValue)
                {
                    // Deduct from specific batch
                    var batch = await _context.ProductBatches.FindAsync(batchId.Value);
                    if (batch == null || batch.RemainingQuantity < quantity)
                        return false;

                    batch.RemainingQuantity -= quantity;
                }

                var stock = await GetStockAsync(productId, locationId);
                if (stock == null || stock.Quantity < quantity)
                    return false;

                stock.Quantity -= quantity;
                stock.LastUpdated = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                await CheckAndCreateAlertsAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict deducting {Quantity} of Product {ProductId} at Location {LocationId} (BatchId {BatchId})", quantity, productId, locationId, batchId);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deduct {Quantity} of Product {ProductId} at Location {LocationId} (BatchId {BatchId})", quantity, productId, locationId, batchId);
                return false;
            }
        }

        public async Task<Dictionary<int, int>> GetStockLevelsByLocationAsync(int productId)
        {
            var stocks = await GetStocksByProductAsync(productId);
            return stocks.ToDictionary(s => s.LocationId, s => s.Quantity);
        }

        public async Task CheckAndCreateAlertsAsync()
        {
            await _alertService.GenerateStockAlertsAsync();
        }
    }
}
