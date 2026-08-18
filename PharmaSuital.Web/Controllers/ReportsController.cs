using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 8. REPORTS CONTROLLER - Reports & Analytics
    // ========================================================================
    [Authorize]
    public class ReportsController : Controller
    {
        // Canonical product categories — matches the <select> in Views/Products/Create.cshtml/Edit.cshtml,
        // reused here instead of the report views' previous, inconsistent hardcoded lists.
        private static readonly string[] ProductCategories =
        {
            "Tablet", "Capsule", "Syrup", "Injection", "Ointment", "Cream",
            "Drops", "Inhaler", "Powder", "Suppository", "Medical Equipment", "Other"
        };

        private readonly IReportService _reportService;
        private readonly ISaleService _saleService;
        private readonly IProductService _productService;
        private readonly ILocationService _locationService;
        private readonly IClientService _clientService;
        private readonly ILoanService _loanService;
        private readonly ITransferService _transferService;

        public ReportsController(
            IReportService reportService,
            ISaleService saleService,
            IProductService productService,
            ILocationService locationService,
            IClientService clientService,
            ILoanService loanService,
            ITransferService transferService)
        {
            _reportService = reportService;
            _saleService = saleService;
            _productService = productService;
            _locationService = locationService;
            _clientService = clientService;
            _loanService = loanService;
            _transferService = transferService;
        }

        // GET: /Reports
        public async Task<IActionResult> Index()
        {
            // Reuse the dashboard aggregate (already computes Today's Sales/Low Stock/Expiring counts)
            // instead of the old client-side Math.random() "quick stats".
            var dashboard = await _reportService.GetDashboardDataAsync();
            return View(dashboard);
        }

        // GET: /Reports/Sales
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Sales(DateTime? startDate, DateTime? endDate, int? locationId, string category, int pageNumber = 1)
        {
            var start = (startDate ?? DateTime.UtcNow.AddMonths(-1)).Date;
            var end = (endDate ?? DateTime.UtcNow).Date;

            var salesPage = await _saleService.GetSalesReportPagedAsync(pageNumber, 20, start, end, locationId, category);
            var totalAmount = await _saleService.GetTotalSalesAmountAsync(start, end, locationId, category);
            var returnsCount = await _saleService.GetReturnsCountAsync(start, end, locationId, category);
            var trendRevenue = await _saleService.GetSalesTrendAsync(start, end, locationId, category);
            var trendCounts = await _saleService.GetSalesTrendCountsAsync(start, end, locationId, category);
            var paymentTotals = await _saleService.GetPaymentMethodTotalsAsync(start, end, locationId, category);
            var locationTotals = await _saleService.GetLocationTotalsAsync(start, end, category);
            var topProducts = await _saleService.GetTopSellingProductsAsync(start, end, locationId, category);
            var locations = await _locationService.GetAllLocationsAsync();

            var model = new SalesReportViewModel
            {
                Sales = salesPage,
                TotalAmount = totalAmount,
                TotalTransactions = salesPage.TotalCount,
                TotalReturns = returnsCount,
                TrendLabels = trendRevenue.Keys.ToList(),
                TrendRevenue = trendRevenue.Values.ToList(),
                TrendTransactionCounts = trendCounts.Values.ToList(),
                PaymentMethodTotals = paymentTotals,
                LocationTotals = locationTotals,
                TopProducts = topProducts.ToList(),
                Locations = locations,
                Categories = ProductCategories.ToList(),
                StartDate = start.ToString("yyyy-MM-dd"),
                EndDate = end.ToString("yyyy-MM-dd"),
                LocationId = locationId,
                Category = category
            };

            return View(model);
        }

        // GET: /Reports/Stock
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Stock(int? locationId, string category, string status, int pageNumber = 1)
        {
            var productsPage = await _productService.GetProductsForStockReportPagedAsync(pageNumber, 20, locationId, category, status);
            var summary = await _productService.GetStockSummaryAsync(locationId, category);
            var categoryQuantities = await _productService.GetStockQuantityByCategoryAsync(locationId);
            var categoryValues = await _productService.GetStockValueByCategoryAsync(locationId);
            var restockRecommendations = await _productService.GetRestockRecommendationsAsync(locationId);
            var lowStockProducts = await _productService.GetLowStockProductsAsync();
            var locations = await _locationService.GetAllLocationsAsync();

            var model = new StockReportViewModel
            {
                Products = productsPage,
                TotalProductCount = summary.TotalProducts,
                TotalStockQuantity = summary.TotalQuantity,
                TotalStockValue = summary.TotalValue,
                LowStockCount = summary.LowStockCount,
                CategoryQuantities = categoryQuantities,
                CategoryValues = categoryValues,
                RestockRecommendations = restockRecommendations.ToList(),
                Locations = locations,
                Categories = ProductCategories.ToList(),
                LocationId = locationId,
                Category = category,
                Status = status
            };

            ViewBag.LowStockProducts = lowStockProducts;

            return View(model);
        }

        // GET: /Reports/Expiry
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Expiry(int days = 90, int? locationId = null, string category = null, int pageNumber = 1)
        {
            var batchesPage = await _productService.GetExpiringBatchesPagedAsync(pageNumber, 20, days, locationId, category);
            var summary = await _productService.GetExpirySummaryAsync(days, locationId, category);
            var timeline = await _productService.GetExpiryTimelineAsync(days, locationId, category);
            var categoryBreakdown = await _productService.GetExpiryCategoryBreakdownAsync(days, locationId);
            var monthlyForecast = await _productService.GetExpiryMonthlyForecastAsync(6, locationId);
            var locations = await _locationService.GetAllLocationsAsync();

            var model = new ExpiryReportViewModel
            {
                Batches = batchesPage,
                TotalExpiringCount = summary.Total,
                CriticalCount = summary.Critical,
                WarningCount = summary.Warning,
                TimelineLabels = timeline,
                CategoryExpiryCounts = categoryBreakdown,
                MonthlyForecast = monthlyForecast,
                Locations = locations,
                Categories = ProductCategories.ToList(),
                Days = days,
                LocationId = locationId,
                Category = category
            };

            return View(model);
        }

        // GET: /Reports/Clients
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Clients(string searchTerm, int pageNumber = 1)
        {
            var clientsPage = await _clientService.GetClientReportPagedAsync(pageNumber, 20, searchTerm);
            var summary = await _clientService.GetClientReportSummaryAsync(searchTerm);

            var model = new ClientReportViewModel
            {
                Clients = clientsPage,
                TotalActiveClients = summary.TotalActiveClients,
                TotalRevenueFromClients = summary.TotalRevenue,
                SearchTerm = searchTerm
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> DownloadClientReport()
        {
            var pdfBytes = await _reportService.GenerateClientReportAsync();
            return File(pdfBytes, "application/pdf", $"ClientReport_{DateTime.UtcNow:yyyyMMdd}.pdf");
        }

        // GET: /Reports/Loans
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Loans(string status, int pageNumber = 1)
        {
            var loansPage = await _loanService.GetLoansPagedAsync(pageNumber, 20, status);
            var summary = await _loanService.GetLoanSummaryAsync(status);

            var model = new LoanReportViewModel
            {
                Loans = loansPage,
                TotalOutstandingLoans = summary.TotalOutstandingLoans,
                TotalOutstandingAmount = summary.TotalOutstandingAmount,
                OverdueCount = summary.OverdueCount,
                Status = status
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> DownloadLoanReport(string status = null)
        {
            var pdfBytes = await _reportService.GenerateLoanReportAsync(status);
            return File(pdfBytes, "application/pdf", $"LoanReport_{DateTime.UtcNow:yyyyMMdd}.pdf");
        }

        // GET: /Reports/Transfers
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Transfers(string status, int pageNumber = 1)
        {
            var transfersPage = await _transferService.GetTransfersPagedAsync(pageNumber, 20, status);
            var statusCounts = await _transferService.GetTransferStatusCountsAsync();

            var model = new TransferReportViewModel
            {
                Transfers = transfersPage,
                StatusCounts = statusCounts,
                Status = status
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> DownloadTransferReport(string status = null)
        {
            var pdfBytes = await _reportService.GenerateTransferReportAsync(status);
            return File(pdfBytes, "application/pdf", $"TransferReport_{DateTime.UtcNow:yyyyMMdd}.pdf");
        }

        // GET: /Reports/Financial
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Financial(DateTime? startDate, DateTime? endDate, int? locationId)
        {
            var start = (startDate ?? DateTime.UtcNow.AddMonths(-1)).Date;
            var end = (endDate ?? DateTime.UtcNow).Date;

            var model = await _saleService.GetFinancialReportAsync(start, end, locationId);
            model.Locations = await _locationService.GetAllLocationsAsync();
            model.StartDate = start.ToString("yyyy-MM-dd");
            model.EndDate = end.ToString("yyyy-MM-dd");
            model.LocationId = locationId;

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadFinancialReport(DateTime startDate, DateTime endDate, int? locationId = null)
        {
            var pdfBytes = await _reportService.GenerateFinancialReportAsync(startDate, endDate, locationId);
            return File(pdfBytes, "application/pdf", $"FinancialReport_{startDate:yyyyMMdd}_{endDate:yyyyMMdd}.pdf");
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
