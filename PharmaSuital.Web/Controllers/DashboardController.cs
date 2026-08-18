using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 2. DASHBOARD CONTROLLER - Main Dashboard
    // ========================================================================
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IReportService _reportService;
        private readonly IAlertService _alertService;

        public DashboardController(IReportService reportService, IAlertService alertService)
        {
            _reportService = reportService;
            _alertService = alertService;
        }

        // GET: /Dashboard/Index
        public async Task<IActionResult> Index()
        {
            var dashboardData = await _reportService.GetDashboardDataAsync();
            return View(dashboardData);
        }

        // GET: /Dashboard/Alerts
        public async Task<IActionResult> Alerts()
        {
            var alerts = await _alertService.GetActiveAlertsAsync();
            return View(alerts);
        }

        // POST: /Dashboard/ResolveAlert
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResolveAlert(int id)
        {
            var result = await _alertService.ResolveAlertAsync(id);
            if (result)
            {
                TempData["Success"] = "Alert resolved successfully!";
            }
            else
            {
                TempData["Error"] = "Failed to resolve alert.";
            }
            return RedirectToAction("Alerts");
        }
    }
}
