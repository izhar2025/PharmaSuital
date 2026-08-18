using PharmaSuital.Models.Entities;

namespace PharmaSuital.Models.ViewModels
{
    // View model for the new Reports/Loans screen — Loans/LoanService already exist as a full
    // feature, this just surfaces them in Reports for the first time.
    public class LoanReportViewModel
    {
        public PagedResult<LoanSale> Loans { get; set; }
        public int TotalOutstandingLoans { get; set; }
        public decimal TotalOutstandingAmount { get; set; }
        public int OverdueCount { get; set; }
        public string Status { get; set; }
    }
}
