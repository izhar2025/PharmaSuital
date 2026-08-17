using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 9. STOCK CONTROLLER - Stock Management
    // ========================================================================
    [Authorize(Roles = "Admin,WarehouseStaff,StoreManager")]
    public class StockController : Controller
    {
        private readonly IStockService _stockService;
        private readonly IProductService _productService;
        private readonly ILocationService _locationService;

        public StockController(
            IStockService stockService,
            IProductService productService,
            ILocationService locationService)
        {
            _stockService = stockService;
            _productService = productService;
            _locationService = locationService;
        }

        // GET: /Stock
        public async Task<IActionResult> Index(int? locationId)
        {
            IEnumerable<Stock> stocks;

            if (locationId.HasValue)
            {
                stocks = await _stockService.GetStocksByLocationAsync(locationId.Value);
                var location = await _locationService.GetLocationByIdAsync(locationId.Value);
                ViewBag.LocationName = location?.Name;
            }
            else
            {
                // Get all stocks grouped by product
                var products = await _productService.GetAllProductsAsync();
                stocks = products.SelectMany(p => p.Stocks ?? new List<Stock>());
            }

            var locations = await _locationService.GetAllLocationsAsync();
            ViewBag.Locations = locations;
            ViewBag.SelectedLocationId = locationId;

            return View(stocks);
        }

        // GET: /Stock/Adjust
        public async Task<IActionResult> Adjust()
        {
            var products = await _productService.GetAllProductsAsync();
            var locations = await _locationService.GetAllLocationsAsync();

            ViewBag.Products = products;
            ViewBag.Locations = locations;

            return View();
        }

        // POST: /Stock/Adjust
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Adjust(int productId, int locationId, int quantity, string reason)
        {
            if (ModelState.IsValid)
            {
                var result = await _stockService.AdjustStockAsync(productId, locationId, quantity, reason);
                if (result)
                {
                    TempData["Success"] = "Stock adjusted successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to adjust stock.");
            }

            var products = await _productService.GetAllProductsAsync();
            var locations = await _locationService.GetAllLocationsAsync();

            ViewBag.Products = products;
            ViewBag.Locations = locations;

            return View();
        }

        // GET: /Stock/ProductStock/5
        public async Task<IActionResult> ProductStock(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var stocks = await _stockService.GetStocksByProductAsync(id);
            var stockLevels = await _stockService.GetStockLevelsByLocationAsync(id);

            ViewBag.Product = product;
            ViewBag.StockLevels = stockLevels;

            return View(stocks);
        }
    }
}
