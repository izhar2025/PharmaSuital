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
        public async Task<IActionResult> Index(DateTime? startDate, DateTime? endDate)
        {
            IEnumerable<Sale> sales;

            if (startDate.HasValue && endDate.HasValue)
            {
                sales = await _saleService.GetSalesByDateRangeAsync(startDate.Value, endDate.Value);
                ViewBag.StartDate = startDate.Value.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate.Value.ToString("yyyy-MM-dd");
            }
            else
            {
                sales = await _saleService.GetAllSalesAsync();
            }

            return View(sales);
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

        // GET: /Sales/Create (POS Interface)
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Create()
        {
            var products = await _productService.GetAllProductsAsync();
            var locations = await _locationService.GetAllLocationsAsync();
            var clients = await _clientService.GetAllClientsAsync();

            ViewBag.Products = products;
            ViewBag.Locations = locations;
            ViewBag.Clients = clients;

            return View();
        }

        // POST: /Sales/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Create(Sale sale, List<SaleItemViewModel> items, IFormFile? prescriptionImage)
        {
            ModelState.Remove("sale.SoldByUserId");
            ModelState.Remove("sale.InvoiceNumber");
            if ( ModelState.IsValid && items != null && items.Any())
            {
                var user = await _userManager.GetUserAsync(User);
                sale.SoldByUserId = user.Id;

                // Handle prescription image upload
                if (prescriptionImage != null)
                {
                    var invoiceNumber = await _saleService.GenerateInvoiceNumberAsync();
                    var imagePath = await _fileService.SavePrescriptionImageAsync(prescriptionImage, invoiceNumber);
                    if (imagePath != null)
                    {
                        sale.PrescriptionImagePath = imagePath;
                        sale.HasPrescription = true;
                    }
                }

                var result = await _saleService.CreateSaleAsync(sale, items);
                if (result)
                {
                    TempData["Success"] = "Sale completed successfully!";
                    return RedirectToAction("Invoice", new { invoiceNumber = sale.InvoiceNumber });
                }
                ModelState.AddModelError("", "Failed to create sale. Check stock availability.");
            }

            var products = await _productService.GetAllProductsAsync();
            var locations = await _locationService.GetAllLocationsAsync();
            var clients = await _clientService.GetAllClientsAsync();

            ViewBag.Products = products;
            ViewBag.Locations = locations;
            ViewBag.Clients = clients;

            return View();
        }


        [HttpPost]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> CreateWithLoan(Sale sale, List<SaleItemViewModel> items,
    bool isLoan, int? numberOfInstallments, DateTime? dueDate, decimal? interestRate)
        {
            if (isLoan && !sale.ClientId.HasValue)
            {
                TempData["Error"] = "Loan sales require a registered client!";
                return RedirectToAction("Create");
            }

            // Create sale first
            var user = await _userManager.GetUserAsync(User);
            sale.SoldByUserId = user.Id;
            sale.IsLoan = isLoan;

            var saleCreated = await _saleService.CreateSaleAsync(sale, items);
            if (!saleCreated)
            {
                TempData["Error"] = "Failed to create sale.";
                return RedirectToAction("Create");
            }

            // Create loan if applicable
            if (isLoan)
            {
                var loan = new LoanSale
                {
                    SaleId = sale.Id,
                    ClientId = sale.ClientId.Value,
                    TotalAmount = sale.TotalAmount,
                    DueDate = dueDate,
                    InterestRate = interestRate,
                    NumberOfInstallments = numberOfInstallments,
                    ApprovedByUserId = user.Id,
                    ApprovedAt = DateTime.UtcNow
                };

                await _loanService.CreateLoanAsync(loan);
            }

            TempData["Success"] = isLoan ?
                "Sale created with loan successfully!" :
                "Sale completed successfully!";

            return RedirectToAction("Invoice", new { invoiceNumber = sale.InvoiceNumber });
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
