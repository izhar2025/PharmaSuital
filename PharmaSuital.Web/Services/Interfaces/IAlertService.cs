using PharmaSuital.Models.Entities;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Alert Service Interface
    public interface IAlertService
    {
        Task<IEnumerable<StockAlert>> GetActiveAlertsAsync();
        Task<IEnumerable<StockAlert>> GetAlertsByTypeAsync(string alertType);
        Task<bool> CreateAlertAsync(StockAlert alert);
        Task<bool> ResolveAlertAsync(int alertId);
        Task GenerateStockAlertsAsync();
        Task GenerateExpiryAlertsAsync();
    }
}
