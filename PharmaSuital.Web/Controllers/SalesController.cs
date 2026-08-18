using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Services.Implementations;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 6. SALES CONTROLLER - Sales & POS
    // ========================================================================
    [Authorize]
    public class SalesController : Controller
    {
        private readonly ISaleService _saleService;
        private readonly ILoanService _loanService;
        private readonly IProductService _productService;
        private readonly ILocationService _locationService;
        private readonly IClientService _clientService;
        private readonly IFileService _fileService;
        private readonly IPdfService _pdfService;
        private readonly UserManager<ApplicationUser> _userManager;

        public SalesController(
            ISaleService saleService,
            ILoanService loanService,
            IProductService productService,
            ILocationService locationService,
            IClientService clientService,
            IFileService fileService,
            IPdfService pdfService,
            UserManager<ApplicationUser> userManager)
        {
            _saleService = saleService;
            _loanService = loanService;
            _productService = productService;
            _locationService = locationService;
            _clientService = clientService;
            _fileService = fileService;
            _pdfService = pdfService;
            _userManager = userManager;
        }

        // GET: /Sales
        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate, int pageNumber = 1)
        {
            if (startDate.HasValue && endDate.HasValue)
            {
                ViewBag.StartDate = startDate.Value.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate.Value.ToString("yyyy-MM-dd");
            }

            var result = await _saleService.GetSalesPagedAsync(pageNumber, 20, startDate, endDate);
            return View(result);
        }

        // GET: /Sales/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var sale = await _saleService.GetSaleByIdAsync(id);
            if (sale == null)
            {
                return NotFound();
            }
            return View(sale);
        }

        // Reloads the Products/Locations/Clients dropdowns used by the POS Create view — needed both
        // on the initial GET and when redisplaying the form after a failed POST.
        private async Task PopulateSaleFormDropdownsAsync()
        {
            ViewBag.Products = await _productService.GetAllProductsAsync();
            ViewBag.Locations = await _locationService.GetAllLocationsAsync();
            ViewBag.Clients = await _clientService.GetAllClientsAsync();
        }

        // GET: /Sales/Create (POS Interface)
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Create()
        {
            await PopulateSaleFormDropdownsAsync();
            return View();
        }

        // POST: /Sales/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Create(SaleCreateViewModel sale, List<SaleItemViewModel> items, IFormFile? prescriptionImage)
        {
            if ( ModelState.IsValid && items != null && items.Any())
            {
                var user = await _userManager.GetUserAsync(User);
                var saleEntity = sale.ToSaleEntity();
                saleEntity.SoldByUserId = user.Id;

                // Handle prescription image upload. The filename token is independent of the invoice
                // number (which is generated atomically inside CreateSaleAsync), so a rejected/retried
                // sale never orphans an uploaded file under a mismatched invoice number.
                if (prescriptionImage != null)
                {
                    var uniqueToken = Guid.NewGuid().ToString("N");
                    var imagePath = await _fileService.SavePrescriptionImageAsync(prescriptionImage, uniqueToken);
                    if (imagePath != null)
                    {
                        saleEntity.PrescriptionImagePath = imagePath;
                        saleEntity.HasPrescription = true;
                    }
                }

                var (success, invoiceNumber) = await _saleService.CreateSaleAsync(saleEntity, items);
                if (success)
                {
                    TempData["Success"] = "Sale completed successfully!";
                    return RedirectToAction("Invoice", new { invoiceNumber });
                }
                ModelState.AddModelError("", "Failed to create sale. Check stock availability.");
            }

            await PopulateSaleFormDropdownsAsync();
            return View();
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> CreateWithLoan(SaleCreateViewModel sale, List<SaleItemViewModel> items,
    bool isLoan, int? numberOfInstallments, DateTime? dueDate, decimal? interestRate)
        {
            if (!ModelState.IsValid || items == null || !items.Any())
            {
                TempData["Error"] = "Please provide valid sale details.";
                return RedirectToAction("Create");
            }

            if (isLoan && !sale.ClientId.HasValue)
            {
                TempData["Error"] = "Loan sales require a registered client!";
                return RedirectToAction("Create");
            }

            var user = await _userManager.GetUserAsync(User);
            var saleEntity = sale.ToSaleEntity();
            saleEntity.SoldByUserId = user.Id;

            // Sale creation, stock deduction, and loan eligibility/creation all happen inside a single
            // transaction in CreateSaleAsync — if the loan is rejected, the sale never persists either.
            LoanSale loan = null;
            if (isLoan)
            {
                loan = new LoanSale
                {
                    ClientId = sale.ClientId!.Value,
                    DueDate = dueDate,
                    InterestRate = interestRate,
                    NumberOfInstallments = numberOfInstallments,
                    ApprovedByUserId = user.Id,
                    ApprovedAt = DateTime.UtcNow
                };
            }

            var (success, invoiceNumber) = await _saleService.CreateSaleAsync(saleEntity, items, loan);
            if (!success)
            {
                TempData["Error"] = isLoan
                    ? "Failed to create sale: client is not eligible for a loan of this amount, or stock is unavailable."
                    : "Failed to create sale. Check stock availability.";
                return RedirectToAction("Create");
            }

            TempData["Success"] = isLoan ?
                "Sale created with loan successfully!" :
                "Sale completed successfully!";

            return RedirectToAction("Invoice", new { invoiceNumber });
        }


        // GET: /Sales/Invoice/{invoiceNumber}
        public async Task<IActionResult> Invoice(string invoiceNumber)
        {
            var sale = await _saleService.GetSaleByInvoiceNumberAsync(invoiceNumber);
            if (sale == null)
            {
                return NotFound();
            }
            return View(sale);
        }

        // GET: /Sales/DownloadInvoice/{invoiceNumber}
        public async Task<IActionResult> DownloadInvoice(string invoiceNumber)
        {
            var sale = await _saleService.GetSaleByInvoiceNumberAsync(invoiceNumber);
            if (sale == null)
            {
                return NotFound();
            }

            var pdfBytes = await _pdfService.GenerateInvoicePdfAsync(sale);
            return File(pdfBytes, "application/pdf", $"Invoice_{invoiceNumber}.pdf");
        }

        // GET: /Sales/Return/5
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Return(int id)
        {
            var sale = await _saleService.GetSaleByIdAsync(id);
            if (sale == null || sale.IsReturned)
            {
                return NotFound();
            }

            var saleReturn = new SaleReturn
            {
                SaleId = id
            };

            ViewBag.Sale = sale;
            return View(saleReturn);
        }

        // POST: /Sales/Return
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Return(SaleReturn saleReturn)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                saleReturn.ProcessedByUserId = user.Id;

                var result = await _saleService.ProcessReturnAsync(saleReturn);
                if (result)
                {
                    TempData["Success"] = "Sale return processed successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to process return.");
            }

            var sale = await _saleService.GetSaleByIdAsync(saleReturn.SaleId);
            ViewBag.Sale = sale;
            return View(saleReturn);
        }
    }
}
