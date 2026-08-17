using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    [Authorize]
    public class LoansController : Controller
    {
        private readonly ILoanService _loanService;
        private readonly ISaleService _saleService;
        private readonly IClientService _clientService;
        private readonly UserManager<ApplicationUser> _userManager;

        public LoansController(
            ILoanService loanService,
            ISaleService saleService,
            IClientService clientService,
            UserManager<ApplicationUser> userManager)
        {
            _loanService = loanService;
            _saleService = saleService;
            _clientService = clientService;
            _userManager = userManager;
        }

        // GET: /Loans
        public async Task<IActionResult> Index()
        {
            var loans = await _loanService.GetAllLoansAsync();
            return View(loans);
        }

        // GET: /Loans/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var loan = await _loanService.GetLoanByIdAsync(id);
            if (loan == null)
                return NotFound();

            return View(loan);
        }

        // GET: /Loans/RecordPayment/5
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> RecordPayment(int id)
        {
            var loan = await _loanService.GetLoanByIdAsync(id);
            if (loan == null || loan.Status != "Active")
                return NotFound();

            var payment = new LoanPayment
            {
                LoanSaleId = id,
                Amount = loan.InstallmentAmount ?? loan.RemainingAmount
            };

            ViewBag.Loan = loan;
            return View(payment);
        }

        // POST: /Loans/RecordPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> RecordPayment(LoanPayment payment)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                payment.ReceivedByUserId = user.Id;

                var result = await _loanService.RecordPaymentAsync(payment);
                if (result)
                {
                    TempData["Success"] = "Payment recorded successfully!";
                    return RedirectToAction("Details", new { id = payment.LoanSaleId });
                }
                ModelState.AddModelError("", "Failed to record payment.");
            }

            var loan = await _loanService.GetLoanByIdAsync(payment.LoanSaleId);
            ViewBag.Loan = loan;
            return View(payment);
        }

        // GET: /Loans/Overdue
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Overdue()
        {
            var overdueLoans = await _loanService.GetOverdueLoansAsync();
            return View(overdueLoans);
        }

        // GET: /Loans/ClientLoans/5
        public async Task<IActionResult> ClientLoans(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);
            if (client == null)
                return NotFound();

            var loans = await _loanService.GetActiveLoansByClientAsync(id);
            var totalDebt = await _loanService.GetClientTotalDebtAsync(id);

            ViewBag.Client = client;
            ViewBag.TotalDebt = totalDebt;

            return View(loans);
        }
    }
}
