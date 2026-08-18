using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Services.Implementations
{
    public class LoanService : ILoanService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LoanService> _logger;
        private const decimal MAX_DEBT_LIMIT = 5000.00m; // Configurable

        public LoanService(ApplicationDbContext context, ILogger<LoanService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<LoanSale> CreateLoanAsync(LoanSale loan)
        {
            try
            {
                // Check if client can get loan
                if (!await CanClientGetLoanAsync(loan.ClientId, loan.TotalAmount))
                {
                    return null;
                }

                loan.LoanDate = DateTime.UtcNow;
                loan.PaidAmount = 0;
                loan.RemainingAmount = loan.TotalAmount;
                loan.Status = "Active";

                // Calculate installment if specified
                if (loan.NumberOfInstallments.HasValue && loan.NumberOfInstallments > 0)
                {
                    loan.InstallmentAmount = loan.TotalAmount / loan.NumberOfInstallments.Value;
                }

                _context.LoanSales.Add(loan);
                await _context.SaveChangesAsync();

                // Update sale
                var sale = await _context.Sales.FindAsync(loan.SaleId);
                if (sale != null)
                {
                    sale.IsLoan = true;
                    await _context.SaveChangesAsync();
                }

                return loan;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create loan for Client {ClientId}, Sale {SaleId}", loan.ClientId, loan.SaleId);
                return null;
            }
        }

        public async Task<LoanSale> GetLoanByIdAsync(int id)
        {
            return await _context.LoanSales
                .Include(l => l.Sale)
                    .ThenInclude(s => s.SaleItems)
                        .ThenInclude(si => si.Product)
                .Include(l => l.Client)
                .Include(l => l.Payments)
                    .ThenInclude(p => p.ReceivedBy)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task<LoanSale> GetLoanBySaleIdAsync(int saleId)
        {
            return await _context.LoanSales
                .Include(l => l.Payments)
                .FirstOrDefaultAsync(l => l.SaleId == saleId);
        }

        public async Task<IEnumerable<LoanSale>> GetAllLoansAsync()
        {
            return await _context.LoanSales
                .Include(l => l.Sale)
                .Include(l => l.Client)
                .OrderByDescending(l => l.LoanDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<LoanSale>> GetActiveLoansByClientAsync(int clientId)
        {
            return await _context.LoanSales
                .Include(l => l.Sale)
                .Include(l => l.Payments)
                .Where(l => l.ClientId == clientId && l.Status == "Active")
                .ToListAsync();
        }

        public async Task<IEnumerable<LoanSale>> GetOverdueLoansAsync()
        {
            var today = DateTime.UtcNow;
            return await _context.LoanSales
                .Include(l => l.Client)
                .Include(l => l.Sale)
                .Where(l => l.Status == "Active" && l.DueDate.HasValue && l.DueDate < today)
                .ToListAsync();
        }

        public async Task<bool> RecordPaymentAsync(LoanPayment payment)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var loan = await GetLoanByIdAsync(payment.LoanSaleId);
                if (loan == null || loan.Status != "Active")
                    return false;

                if (payment.Amount <= 0)
                {
                    _logger.LogWarning("Rejected loan payment for LoanSale {LoanSaleId}: non-positive amount {Amount}", payment.LoanSaleId, payment.Amount);
                    return false;
                }

                if (payment.Amount > loan.RemainingAmount)
                {
                    _logger.LogWarning("Rejected loan payment for LoanSale {LoanSaleId}: amount {Amount} exceeds remaining balance {RemainingAmount}", payment.LoanSaleId, payment.Amount, loan.RemainingAmount);
                    return false;
                }

                // Add payment
                payment.PaymentDate = DateTime.UtcNow;
                _context.LoanPayments.Add(payment);

                // Update loan
                loan.PaidAmount += payment.Amount;
                loan.RemainingAmount = loan.TotalAmount - loan.PaidAmount;

                // Check if fully paid
                if (loan.RemainingAmount <= 0)
                {
                    loan.Status = "Paid";
                    loan.RemainingAmount = 0;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict recording payment for LoanSale {LoanSaleId}", payment.LoanSaleId);
                await transaction.RollbackAsync();
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to record payment for LoanSale {LoanSaleId}", payment.LoanSaleId);
                await transaction.RollbackAsync();
                return false;
            }
        }

        public async Task<decimal> GetClientTotalDebtAsync(int clientId)
        {
            return await _context.LoanSales
                .Where(l => l.ClientId == clientId && l.Status == "Active")
                .SumAsync(l => l.RemainingAmount);
        }

        public async Task<bool> CanClientGetLoanAsync(int clientId, decimal requestedAmount)
        {
            var currentDebt = await GetClientTotalDebtAsync(clientId);
            return (currentDebt + requestedAmount) <= MAX_DEBT_LIMIT;
        }

        public async Task<bool> MarkAsOverdueAsync(int loanId)
        {
            var loan = await _context.LoanSales.FindAsync(loanId);
            if (loan == null) return false;

            loan.Status = "Overdue";
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> MarkAsPaidAsync(int loanId)
        {
            var loan = await _context.LoanSales.FindAsync(loanId);
            if (loan == null) return false;

            loan.Status = "Paid";
            loan.RemainingAmount = 0;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<PagedResult<LoanSale>> GetLoansPagedAsync(int pageNumber, int pageSize, string status = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            var query = _context.LoanSales
                .Include(l => l.Sale)
                .Include(l => l.Client)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(l => l.Status == status);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(l => l.LoanDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<LoanSale>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<(int TotalOutstandingLoans, decimal TotalOutstandingAmount, int OverdueCount)> GetLoanSummaryAsync(string status = null)
        {
            var query = _context.LoanSales.AsQueryable();
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(l => l.Status == status);
            }

            var loans = await query.ToListAsync();
            var outstanding = loans.Where(l => l.Status == "Active" || l.Status == "Overdue").ToList();
            var overdueCount = loans.Count(l => l.Status == "Overdue" ||
                (l.Status == "Active" && l.DueDate.HasValue && l.DueDate < DateTime.UtcNow));

            return (outstanding.Count, outstanding.Sum(l => l.RemainingAmount), overdueCount);
        }
    }
}