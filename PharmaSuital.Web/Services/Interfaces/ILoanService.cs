using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    public interface ILoanService
    {
        Task<LoanSale> CreateLoanAsync(LoanSale loan);
        Task<LoanSale> GetLoanByIdAsync(int id);
        Task<LoanSale> GetLoanBySaleIdAsync(int saleId);
        Task<IEnumerable<LoanSale>> GetAllLoansAsync();
        Task<IEnumerable<LoanSale>> GetActiveLoansByClientAsync(int clientId);
        Task<IEnumerable<LoanSale>> GetOverdueLoansAsync();
        Task<bool> RecordPaymentAsync(LoanPayment payment);
        Task<decimal> GetClientTotalDebtAsync(int clientId);
        Task<bool> CanClientGetLoanAsync(int clientId, decimal requestedAmount);
        Task<bool> MarkAsOverdueAsync(int loanId);
        Task<bool> MarkAsPaidAsync(int loanId);

        // Loan report support (Reports/Loans)
        Task<PagedResult<LoanSale>> GetLoansPagedAsync(int pageNumber, int pageSize, string status = null);
        Task<(int TotalOutstandingLoans, decimal TotalOutstandingAmount, int OverdueCount)> GetLoanSummaryAsync(string status = null);
    }
}
