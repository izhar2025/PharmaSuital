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
        Task<PagedResult<Sale>> GetSalesPagedAsync(int pageNumber, int pageSize, DateTime? startDate = null, DateTime? endDate = null);
        Task<IEnumerable<Sale>> GetSalesByDateRangeAsync(DateTime startDate, DateTime endDate);
        Task<IEnumerable<Sale>> GetSalesByLocationAsync(int locationId);
        Task<IEnumerable<Sale>> GetSalesByClientAsync(int clientId);
        Task<string> GenerateInvoiceNumberAsync();

        /// <summary>
        /// Creates a sale (and, if <paramref name="loan"/> is supplied, an associated loan) as a single
        /// atomic operation: the sale, its stock deductions, and the loan eligibility check/creation all
        /// succeed or all roll back together. Returns the generated invoice number on success.
        /// </summary>
        Task<(bool Success, string InvoiceNumber)> CreateSaleAsync(Sale sale, List<SaleItemViewModel> items, LoanSale loan = null);
        Task<bool> ProcessReturnAsync(SaleReturn saleReturn);
        Task<decimal> GetTotalSalesAmountAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null);
        Task<Dictionary<string, decimal>> GetMonthlySalesDataAsync(int year);
        Task<IEnumerable<Sale>> GetRecentSalesAsync(int count = 10);

        // Sales report support (Reports/Sales) — paginated + filtered by location/category, plus the
        // aggregate/chart data the report view needs, all computed server-side rather than mocked in JS.
        Task<PagedResult<Sale>> GetSalesReportPagedAsync(int pageNumber, int pageSize, DateTime startDate, DateTime endDate, int? locationId = null, string category = null);
        Task<int> GetReturnsCountAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null);
        Task<Dictionary<string, decimal>> GetSalesTrendAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null);
        Task<Dictionary<string, int>> GetSalesTrendCountsAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null);
        Task<Dictionary<string, decimal>> GetPaymentMethodTotalsAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null);
        Task<Dictionary<string, decimal>> GetLocationTotalsAsync(DateTime startDate, DateTime endDate, string category = null);
        Task<IEnumerable<TopProductViewModel>> GetTopSellingProductsAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null, int count = 5);

        // Financial report support (Reports/Financial) — revenue vs. cost-of-goods-sold and gross
        // margin computed from SaleItems.
        Task<FinancialReportViewModel> GetFinancialReportAsync(DateTime startDate, DateTime endDate, int? locationId = null);
    }
}
