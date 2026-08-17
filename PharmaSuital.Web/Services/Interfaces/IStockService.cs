using PharmaSuital.Models.Entities;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Stock Service Interface
    public interface IStockService
    {
        Task<Stock> GetStockAsync(int productId, int locationId);
        Task<IEnumerable<Stock>> GetStocksByLocationAsync(int locationId);
        Task<IEnumerable<Stock>> GetStocksByProductAsync(int productId);
        Task<int> GetTotalStockByProductAsync(int productId);
        Task<bool> AddStockAsync(Stock stock);
        Task<bool> UpdateStockAsync(Stock stock);
        Task<bool> AdjustStockAsync(int productId, int locationId, int quantity, string reason);
        Task<bool> DeductStockAsync(int productId, int locationId, int quantity, int? batchId = null);
        Task<Dictionary<int, int>> GetStockLevelsByLocationAsync(int productId);
        Task CheckAndCreateAlertsAsync();
    }
}
