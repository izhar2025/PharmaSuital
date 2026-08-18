using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Product Service Interface
    public interface IProductService
    {
        Task<IEnumerable<Product>> GetAllProductsAsync();
        Task<PagedResult<Product>> GetProductsPagedAsync(int pageNumber, int pageSize, string searchTerm = null);

        // Stock report support (Reports/Stock) — paginated + filtered by location/category/status,
        // plus the aggregate/chart data the report view needs.
        Task<PagedResult<Product>> GetProductsForStockReportPagedAsync(int pageNumber, int pageSize, int? locationId = null, string category = null, string status = null);
        Task<(int TotalProducts, int TotalQuantity, decimal TotalValue, int LowStockCount)> GetStockSummaryAsync(int? locationId = null, string category = null);
        Task<Dictionary<string, int>> GetStockQuantityByCategoryAsync(int? locationId = null);
        Task<Dictionary<string, decimal>> GetStockValueByCategoryAsync(int? locationId = null);
        Task<IEnumerable<RestockRecommendationViewModel>> GetRestockRecommendationsAsync(int? locationId = null);

        // Expiry report support (Reports/Expiry) — paginated + filtered by location/category,
        // plus the aggregate/chart data the report view needs.
        Task<PagedResult<ProductBatch>> GetExpiringBatchesPagedAsync(int pageNumber, int pageSize, int days, int? locationId = null, string category = null);
        Task<(int Total, int Critical, int Warning)> GetExpirySummaryAsync(int days, int? locationId = null, string category = null);
        Task<Dictionary<string, int>> GetExpiryTimelineAsync(int days, int? locationId = null, string category = null);
        Task<Dictionary<string, int>> GetExpiryCategoryBreakdownAsync(int days, int? locationId = null);
        Task<Dictionary<string, int>> GetExpiryMonthlyForecastAsync(int monthsAhead = 6, int? locationId = null);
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
