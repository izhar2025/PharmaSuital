using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{

    public interface IPdfService
    {
        Task<byte[]> GenerateInvoicePdfAsync(Sale sale);
        Task<byte[]> GenerateSalesReportPdfAsync(DateTime startDate, DateTime endDate);
        Task<byte[]> GenerateStockReportAsync(int? locationId = null);
        Task<byte[]> GenerateExpiryReportAsync(int days = 90);
        Task<byte[]> GenerateReportPdfAsync(string title, object data);
        Task<byte[]> GenerateClientReportPdfAsync();
        Task<byte[]> GenerateLoanReportPdfAsync(string status = null);
        Task<byte[]> GenerateTransferReportPdfAsync(string status = null);
        Task<byte[]> GenerateFinancialReportPdfAsync(FinancialReportViewModel report, DateTime startDate, DateTime endDate);
    }

}
