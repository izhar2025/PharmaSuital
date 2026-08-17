using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Sale Service Interface
    public interface ISaleService
    {
        Task<Sale> GetSaleByIdAsync(int id);
        Task<Sale> GetSaleByInvoiceNumberAsync(string invoiceNumber);
        Task<IEnumerable<Sale>> GetAllSalesAsync();
        Task<IEnumerable<Sale>> GetSalesByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Sale>> GetSalesByLocationAsync(int locationId);
        Task<IEnumerable<Sale>> GetSalesByClientAsync(int clientId);
        Task<string> GenerateInvoiceNumberAsync();
        Task<bool> CreateSaleAsync(Sale sale, List<SaleItemViewModel> items);
        Task<bool> ProcessReturnAsync(SaleReturn saleReturn);
        Task<decimal> GetTotalSalesAmountAsync(DateTime startDate, DateTime endDate);
        Task<Dictionary<string, decimal>> GetMonthlySalesDataAsync(int year);
        Task<IEnumerable<Sale>> GetRecentSalesAsync(int count = 10);
    }
}
