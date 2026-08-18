using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;
    private readonly ISaleService _saleService;
    private readonly IProductService _productService;
    private readonly IPdfService _pdfService;

    public ReportService(
        ApplicationDbContext context,
        ISaleService saleService,
        IProductService productService,
        IPdfService pdfService)
    {
        _context = context;
        _saleService = saleService;
        _productService = productService;
        _pdfService = pdfService;
    }

    public async Task<DashboardViewModel> GetDashboardDataAsync()
    {
        var today = DateTime.UtcNow.Date;
        var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);

        var dashboard = new DashboardViewModel
        {
            TotalProducts = await _context.Products.CountAsync(p => p.IsActive),
            TotalLocations = await _context.Locations.CountAsync(l => l.IsActive),
            TotalClients = await _context.Clients.CountAsync(c => c.IsActive),
            LowStockCount = (await _productService.GetLowStockProductsAsync()).Count(),
            ExpiringProductsCount = (await _productService.GetExpiringBatchesAsync(90)).Count(),
            TodaysSales = await _saleService.GetTotalSalesAmountAsync(today, today.AddDays(1)),
            MonthSales = await _saleService.GetTotalSalesAmountAsync(firstDayOfMonth, today.AddDays(1)),
            RecentAlerts = (await _context.StockAlerts
                .Include(a => a.Product)
                .Include(a => a.Location)
                .Where(a => !a.IsResolved)
                .OrderByDescending(a => a.CreatedAt)
                .Take(10)
                .ToListAsync()),
            RecentSales = (await _saleService.GetRecentSalesAsync(10)).ToList(),
            MonthlySalesData = await _saleService.GetMonthlySalesDataAsync(today.Year)
        };

        return dashboard;
    }

    public async Task<byte[]> GenerateSalesReportAsync(DateTime startDate, DateTime endDate)
    {
        return await _pdfService.GenerateSalesReportPdfAsync(startDate, endDate);
    }

    public async Task<byte[]> GenerateStockReportAsync(int? locationId = null)
    {
        return await _pdfService.GenerateStockReportAsync(locationId);
    }

    public async Task<byte[]> GenerateExpiryReportAsync(int days = 90)
    {
        return await _pdfService.GenerateExpiryReportAsync(days);
    }

    public async Task<byte[]> GenerateClientReportAsync()
    {
        return await _pdfService.GenerateClientReportPdfAsync();
    }

    public async Task<byte[]> GenerateLoanReportAsync(string status = null)
    {
        return await _pdfService.GenerateLoanReportPdfAsync(status);
    }

    public async Task<byte[]> GenerateTransferReportAsync(string status = null)
    {
        return await _pdfService.GenerateTransferReportPdfAsync(status);
    }

    public async Task<byte[]> GenerateFinancialReportAsync(DateTime startDate, DateTime endDate, int? locationId = null)
    {
        var report = await _saleService.GetFinancialReportAsync(startDate, endDate, locationId);
        return await _pdfService.GenerateFinancialReportPdfAsync(report, startDate, endDate);
    }
}
