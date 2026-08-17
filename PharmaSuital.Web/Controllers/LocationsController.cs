using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 4. LOCATIONS CONTROLLER - Location Management
    // ========================================================================
    [Authorize]
    public class LocationsController : Controller
    {
        private readonly ILocationService _locationService;
        private readonly IStockService _stockService;

        public LocationsController(ILocationService locationService, IStockService stockService)
        {
            _locationService = locationService;
            _stockService = stockService;
        }

        // GET: /Locations
        public async Task<IActionResult> Index()
        {
            var locations = await _locationService.GetAllLocationsAsync();
            return View(locations);
        }

        // GET: /Locations/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var location = await _locationService.GetLocationByIdAsync(id);
            if (location == null)
            {
                return NotFound();
            }

            var stocks = await _stockService.GetStocksByLocationAsync(id);
            var totalStock = await _locationService.GetTotalStockAtLocationAsync(id);

            ViewBag.Stocks = stocks;
            ViewBag.TotalStock = totalStock;

            return View(location);
        }

        // GET: /Locations/Create
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Locations/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Location location)
        {
            ModelState.Remove("Sales");
            ModelState.Remove("Stocks");
            ModelState.Remove("TransfersTo");
            ModelState.Remove("TransfersFrom");
            if (ModelState.IsValid)
            {
                var result = await _locationService.CreateLocationAsync(location);
                if (result)
                {
                    TempData["Success"] = "Location created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to create location.");
            }
            return View(location);
        }

        // GET: /Locations/Edit/5
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var location = await _locationService.GetLocationByIdAsync(id);
            if (location == null)
            {
                return NotFound();
            }
            return View(location);
        }

        // POST: /Locations/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, Location location)
        {
            if (id != location.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var result = await _locationService.UpdateLocationAsync(location);
                if (result)
                {
                    TempData["Success"] = "Location updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to update location.");
            }
            return View(location);
        }

        // POST: /Locations/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _locationService.DeleteLocationAsync(id);
            if (result)
            {
                TempData["Success"] = "Location deleted successfully!";
            }
            else
            {
                TempData["Error"] = "Cannot delete location with existing stock.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
