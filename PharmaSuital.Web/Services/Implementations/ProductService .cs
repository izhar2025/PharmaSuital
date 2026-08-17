using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // PRODUCT SERVICE IMPLEMENTATION
    // ========================================================================
    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;

        public ProductService(ApplicationDbContext context)
        {
            _context = context;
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
            catch
            {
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
            catch
            {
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
            catch
            {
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
            catch
            {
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
