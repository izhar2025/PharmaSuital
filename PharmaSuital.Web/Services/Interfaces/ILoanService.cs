using PharmaSuital.Models.Entities;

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
    }
}
