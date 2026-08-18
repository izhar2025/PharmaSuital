using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 8. REPORTS CONTROLLER - Reports & Analytics
    // ========================================================================
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly IReportService _reportService;
        private readonly ISaleService _saleService;
        private readonly IProductService _productService;

        public ReportsController(
            IReportService reportService,
            ISaleService saleService,
            IProductService productService)
        {
            _reportService = reportService;
            _saleService = saleService;
            _productService = productService;
        }

        // GET: /Reports
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Reports/Sales
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Sales(DateTime? startDate, DateTime? endDate)
        {
            var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
            var end = endDate ?? DateTime.UtcNow;

            var sales = await _saleService.GetSalesByDateRangeAsync(start, end);
            var totalAmount = await _saleService.GetTotalSalesAmountAsync(start, end);

            ViewBag.StartDate = start.ToString("yyyy-MM-dd");
            ViewBag.EndDate = end.ToString("yyyy-MM-dd");
            ViewBag.TotalAmount = totalAmount;
            ViewBag.TotalTransactions = sales.Count();

            return View(sales);
        }

        // GET: /Reports/Stock
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Stock()
        {
            var products = await _productService.GetAllProductsForReportAsync();
            var lowStockProducts = await _productService.GetLowStockProductsAsync();

            ViewBag.LowStockProducts = lowStockProducts;

            return View(products);
        }

        // GET: /Reports/Expiry
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Expiry(int days = 90)
        {
            var expiringBatches = await _productService.GetExpiringBatchesForReportAsync(days);
            ViewBag.Days = days;
            return View(expiringBatches);
        }

        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> DownloadSalesReport(DateTime startDate, DateTime endDate)
        {
            var pdfBytes = await _reportService.GenerateSalesReportAsync(startDate, endDate);
            return File(pdfBytes, "application/pdf", $"SalesReport_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.pdf");
        }

        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> DownloadStockReport(int? locationId = null)
        {
            var pdfBytes = await _reportService.GenerateStockReportAsync(locationId);
            return File(pdfBytes, "application/pdf", $"StockReport_{DateTime.UtcNow:yyyyMMdd}.pdf");
        }

        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> DownloadExpiryReport(int days = 90)
        {
            var pdfBytes = await _reportService.GenerateExpiryReportAsync(days);
            return File(pdfBytes, "application/pdf", $"ExpiryReport_{DateTime.UtcNow:yyyyMMdd}.pdf");
        }

    }
}
