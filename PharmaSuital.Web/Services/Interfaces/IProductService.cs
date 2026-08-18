using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Product Service Interface
    public interface IProductService
    {
        Task<IEnumerable<Product>> GetAllProductsAsync();
        Task<PagedResult<Product>> GetProductsPagedAsync(int pageNumber, int pageSize, string searchTerm = null);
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
