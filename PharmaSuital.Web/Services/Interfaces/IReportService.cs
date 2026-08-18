using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    public interface IReportService
    {
        Task<DashboardViewModel> GetDashboardDataAsync();
        Task<byte[]> GenerateSalesReportAsync(DateTime startDate, DateTime endDate);
        Task<byte[]> GenerateStockReportAsync(int? locationId = null);
        Task<byte[]> GenerateExpiryReportAsync(int days = 90);
        Task<byte[]> GenerateClientReportAsync();
        Task<byte[]> GenerateLoanReportAsync(string status = null);
        Task<byte[]> GenerateTransferReportAsync(string status = null);
        Task<byte[]> GenerateFinancialReportAsync(DateTime startDate, DateTime endDate, int? locationId = null);
    }
}
