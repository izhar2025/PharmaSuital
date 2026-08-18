using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // PRODUCT SERVICE IMPLEMENTATION
    // ========================================================================
    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ProductService> _logger;

        public ProductService(ApplicationDbContext context, ILogger<ProductService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<Product>> GetAllProductsAsync()
        {
            return await _context.Products
                .Include(p => p.Batches)
                .Include(p => p.Stocks)
                .Where(p => p.IsActive)
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        public async Task<PagedResult<Product>> GetProductsPagedAsync(int pageNumber, int pageSize, string searchTerm = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            var query = _context.Products
                .Include(p => p.Stocks)
                .Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.SKU.Contains(searchTerm) ||
                    p.GenericName.Contains(searchTerm) ||
                    p.Brand.Contains(searchTerm));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderBy(p => p.Name)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Product>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }


        // Stock status thresholds mirror the badges already used in Views/Reports/Stock.cshtml:
        // out (0) -> critical (<=SafetyStock) -> low (<=ReorderLevel) -> good.
        private static string GetStockStatus(Product product)
        {
            var totalStock = product.Stocks?.Sum(s => s.Quantity) ?? 0;
            if (totalStock == 0) return "out";
            if (totalStock <= product.SafetyStock) return "critical";
            if (totalStock <= product.ReorderLevel) return "low";
            return "good";
        }

        private IQueryable<Product> FilterProductsForStockReport(int? locationId, string category)
        {
            var query = _context.Products
                .Include(p => p.Batches)
                .Include(p => p.Stocks)
                    .ThenInclude(s => s.Location)
                .Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category == category);
            }

            if (locationId.HasValue)
            {
                query = query.Where(p => p.Stocks.Any(s => s.LocationId == locationId.Value));
            }

            return query;
        }

        public async Task<PagedResult<Product>> GetProductsForStockReportPagedAsync(int pageNumber, int pageSize, int? locationId = null, string category = null, string status = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            // Stock status depends on an aggregate (Sum of Stocks.Quantity) compared against per-product
            // thresholds, which doesn't translate to SQL cleanly — materialize the filtered set first
            // (mirrors the existing GetLowStockProductsAsync pattern), then filter/page in memory.
            var products = await FilterProductsForStockReport(locationId, category)
                .OrderBy(p => p.Name)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(status))
            {
                products = products.Where(p => GetStockStatus(p) == status).ToList();
            }

            var totalCount = products.Count;
            var items = products.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

            return new PagedResult<Product>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<(int TotalProducts, int TotalQuantity, decimal TotalValue, int LowStockCount)> GetStockSummaryAsync(int? locationId = null, string category = null)
        {
            var products = await FilterProductsForStockReport(locationId, category).ToListAsync();

            var totalQuantity = products.Sum(p => p.Stocks?.Sum(s => s.Quantity) ?? 0);
            var totalValue = products.Sum(p => (p.Stocks?.Sum(s => s.Quantity) ?? 0) * p.CostPrice);
            var lowStockCount = products.Count(p => GetStockStatus(p) is "low" or "critical" or "out");

            return (products.Count, totalQuantity, totalValue, lowStockCount);
        }

        public async Task<Dictionary<string, int>> GetStockQuantityByCategoryAsync(int? locationId = null)
        {
            var products = await FilterProductsForStockReport(locationId, null).ToListAsync();
            return products
                .GroupBy(p => p.Category)
                .ToDictionary(g => g.Key, g => g.Sum(p => p.Stocks?.Sum(s => s.Quantity) ?? 0));
        }

        public async Task<Dictionary<string, decimal>> GetStockValueByCategoryAsync(int? locationId = null)
        {
            var products = await FilterProductsForStockReport(locationId, null).ToListAsync();
            return products
                .GroupBy(p => p.Category)
                .ToDictionary(g => g.Key, g => g.Sum(p => (p.Stocks?.Sum(s => s.Quantity) ?? 0) * p.CostPrice));
        }

        public async Task<IEnumerable<RestockRecommendationViewModel>> GetRestockRecommendationsAsync(int? locationId = null)
        {
            var products = await FilterProductsForStockReport(locationId, null).ToListAsync();

            return products
                .Select(p =>
                {
                    var currentStock = p.Stocks?.Sum(s => s.Quantity) ?? 0;
                    return new RestockRecommendationViewModel
                    {
                        ProductId = p.Id,
                        ProductName = p.Name,
                        CurrentStock = currentStock,
                        ReorderLevel = p.ReorderLevel,
                        SafetyStock = p.SafetyStock,
                        SuggestedOrderQty = Math.Max(p.SafetyStock + p.ReorderLevel - currentStock, 0)
                    };
                })
                .Where(r => r.CurrentStock <= r.ReorderLevel)
                .OrderBy(r => r.CurrentStock)
                .ToList();
        }

        private IQueryable<ProductBatch> FilterBatchesForExpiryReport(int days, int? locationId, string category)
        {
            var targetDate = DateTime.UtcNow.AddDays(days);
            var query = _context.ProductBatches
                .Include(b => b.Product)
                .Include(b => b.Stocks)
                    .ThenInclude(s => s.Location)
                .Where(b => b.ExpiryDate <= targetDate &&
                           b.ExpiryDate > DateTime.UtcNow &&
                           b.RemainingQuantity > 0);

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(b => b.Product.Category == category);
            }

            if (locationId.HasValue)
            {
                query = query.Where(b => b.Stocks.Any(s => s.LocationId == locationId.Value));
            }

            return query;
        }

        public async Task<PagedResult<ProductBatch>> GetExpiringBatchesPagedAsync(int pageNumber, int pageSize, int days, int? locationId = null, string category = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            var filtered = FilterBatchesForExpiryReport(days, locationId, category);
            var totalCount = await filtered.CountAsync();
            var items = await filtered
                .OrderBy(b => b.ExpiryDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<ProductBatch>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<(int Total, int Critical, int Warning)> GetExpirySummaryAsync(int days, int? locationId = null, string category = null)
        {
            var batches = await FilterBatchesForExpiryReport(days, locationId, category).ToListAsync();
            var critical = batches.Count(b => b.DaysUntilExpiry <= 7);
            var warning = batches.Count(b => b.DaysUntilExpiry > 7 && b.DaysUntilExpiry <= 30);
            return (batches.Count, critical, warning);
        }

        public async Task<Dictionary<string, int>> GetExpiryTimelineAsync(int days, int? locationId = null, string category = null)
        {
            var batches = await FilterBatchesForExpiryReport(days, locationId, category).ToListAsync();
            var buckets = new (string Label, int Min, int Max)[]
            {
                ("0-7 days", 0, 7),
                ("8-15 days", 8, 15),
                ("16-30 days", 16, 30),
                ("31-60 days", 31, 60),
                ("61-90 days", 61, 90)
            };

            var result = new Dictionary<string, int>();
            foreach (var bucket in buckets)
            {
                result[bucket.Label] = batches.Count(b => b.DaysUntilExpiry >= bucket.Min && b.DaysUntilExpiry <= bucket.Max);
            }
            return result;
        }

        public async Task<Dictionary<string, int>> GetExpiryCategoryBreakdownAsync(int days, int? locationId = null)
        {
            var batches = await FilterBatchesForExpiryReport(days, locationId, null).ToListAsync();
            return batches
                .GroupBy(b => b.Product?.Category ?? "Unknown")
                .ToDictionary(g => g.Key, g => g.Count());
        }

        public async Task<Dictionary<string, int>> GetExpiryMonthlyForecastAsync(int monthsAhead = 6, int? locationId = null)
        {
            var horizon = DateTime.UtcNow.AddMonths(monthsAhead);
            var query = _context.ProductBatches
                .Include(b => b.Stocks)
                .Where(b => b.ExpiryDate > DateTime.UtcNow && b.ExpiryDate <= horizon && b.RemainingQuantity > 0);

            if (locationId.HasValue)
            {
                query = query.Where(b => b.Stocks.Any(s => s.LocationId == locationId.Value));
            }

            var expiryDates = await query.Select(b => b.ExpiryDate).ToListAsync();

            var result = new Dictionary<string, int>();
            var monthCursor = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
            for (var i = 0; i < monthsAhead; i++)
            {
                var monthStart = monthCursor.AddMonths(i);
                var monthEnd = monthStart.AddMonths(1);
                result[monthStart.ToString("MMM yyyy")] = expiryDates.Count(d => d >= monthStart && d < monthEnd);
            }
            return result;
        }

        public async Task<Product> GetProductByIdAsync(int id)
        {
            return await _context.Products
                .Include(p => p.Batches)
                .Include(p => p.Stocks)
                    .ThenInclude(s => s.Location)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Product> GetProductBySkuAsync(string sku)
        {
            return await _context.Products
                .Include(p => p.Batches)
                .Include(p => p.Stocks)
                .FirstOrDefaultAsync(p => p.SKU == sku);
        }

        public async Task<bool> CreateProductAsync(Product product)
        {
            try
            {
                // Check for duplicate SKU
                if (await _context.Products.AnyAsync(p => p.SKU == product.SKU))
                    return false;

                product.CreatedAt = DateTime.UtcNow;
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Product {SKU}", product.SKU);
                return false;
            }
        }

        public async Task<bool> UpdateProductAsync(Product product)
        {
            try
            {
                product.UpdatedAt = DateTime.UtcNow;
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update Product {ProductId}", product.Id);
                return false;
            }
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);
                if (product == null) return false;

                // Soft delete
                product.IsActive = false;
                product.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Product {ProductId}", id);
                return false;
            }
        }

        public async Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm)
        {
            return await _context.Products
                .Include(p => p.Stocks)
                .Where(p => p.IsActive &&
                    (p.Name.Contains(searchTerm) ||
                     p.SKU.Contains(searchTerm) ||
                     p.GenericName.Contains(searchTerm) ||
                     p.Brand.Contains(searchTerm)))
                .ToListAsync();
        }

        public async Task<IEnumerable<Product>> GetLowStockProductsAsync()
        {
            var products = await _context.Products
                .Include(p => p.Stocks)
                .Where(p => p.IsActive)
                .ToListAsync();

            return products.Where(p =>
                p.Stocks.Sum(s => s.Quantity) <= p.ReorderLevel);
        }

        public async Task<IEnumerable<ProductBatch>> GetExpiringBatchesAsync(int days)
        {
            var targetDate = DateTime.UtcNow.AddDays(days);
            return await _context.ProductBatches
                .Include(b => b.Product)
                .Where(b => b.ExpiryDate <= targetDate &&
                           b.ExpiryDate > DateTime.UtcNow &&
                           b.RemainingQuantity > 0)
                .OrderBy(b => b.ExpiryDate)
                .ToListAsync();
        }

        public async Task<bool> AddBatchAsync(ProductBatch batch)
        {
            try
            {
                batch.CreatedAt = DateTime.UtcNow;
                batch.RemainingQuantity = batch.InitialQuantity;
                _context.ProductBatches.Add(batch);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add batch {BatchNumber} for Product {ProductId}", batch.BatchNumber, batch.ProductId);
                return false;
            }
        }

        public async Task<ProductBatch> GetBatchByIdAsync(int id)
        {
            return await _context.ProductBatches
                .Include(b => b.Product)
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<IEnumerable<ProductBatch>> GetBatchesByProductIdAsync(int productId)
        {
            return await _context.ProductBatches
                .Where(b => b.ProductId == productId)
                .OrderBy(b => b.ExpiryDate) // FIFO
                .ToListAsync();
        }
    }

}
