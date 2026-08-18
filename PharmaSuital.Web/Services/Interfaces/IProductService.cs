using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Product Service Interface
    public interface IProductService
    {
        Task<IEnumerable<Product>> GetAllProductsAsync();
        Task<PagedResult<Product>> GetProductsPagedAsync(int pageNumber, int pageSize, string searchTerm = null);

        // Report-scoped variants: include Location on each Stock so report views can display it.
        // Kept separate from GetAllProductsAsync/GetExpiringBatchesAsync so other callers (e.g.
        // ProductsController) aren't paying for the extra join they don't need.
        Task<IEnumerable<Product>> GetAllProductsForReportAsync();
        Task<IEnumerable<ProductBatch>> GetExpiringBatchesForReportAsync(int days);

        // Stock report support (Reports/Stock) — paginated + filtered by location/category/status,
        // plus the aggregate/chart data the report view needs.
        Task<PagedResult<Product>> GetProductsForStockReportPagedAsync(int pageNumber, int pageSize, int? locationId = null, string category = null, string status = null);
        Task<(int TotalProducts, int TotalQuantity, decimal TotalValue, int LowStockCount)> GetStockSummaryAsync(int? locationId = null, string category = null);
        Task<Dictionary<string, int>> GetStockQuantityByCategoryAsync(int? locationId = null);
        Task<Dictionary<string, decimal>> GetStockValueByCategoryAsync(int? locationId = null);
        Task<IEnumerable<RestockRecommendationViewModel>> GetRestockRecommendationsAsync(int? locationId = null);
        Task<Product> GetProductByIdAsync(int id);
        Task<Product> GetProductBySkuAsync(string sku);
        Task<bool> CreateProductAsync(Product product);
        Task<bool> UpdateProductAsync(Product product);
        Task<bool> DeleteProductAsync(int id);
        Task<IEnumerable<Product>> SearchProductsAsync(string searchTerm);
        Task<IEnumerable<Product>> GetLowStockProductsAsync();
        Task<IEnumerable<ProductBatch>> GetExpiringBatchesAsync(int days);
        Task<bool> AddBatchAsync(ProductBatch batch);
        Task<ProductBatch> GetBatchByIdAsync(int id);
        Task<IEnumerable<ProductBatch>> GetBatchesByProductIdAsync(int productId);
    }
}
