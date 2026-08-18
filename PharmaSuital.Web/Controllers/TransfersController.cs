using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 7. TRANSFERS CONTROLLER - Stock Transfer Management
    // ========================================================================
    [Authorize]
    public class TransfersController : Controller
    {
        private readonly ITransferService _transferService;
        private readonly IProductService _productService;
        private readonly ILocationService _locationService;
        private readonly UserManager<ApplicationUser> _userManager;

        public TransfersController(
            ITransferService transferService,
            IProductService productService,
            ILocationService locationService,
            UserManager<ApplicationUser> userManager)
        {
            _transferService = transferService;
            _productService = productService;
            _locationService = locationService;
            _userManager = userManager;
        }

        // GET: /Transfers
        public async Task<IActionResult> Index(int pageNumber = 1)
        {
            var result = await _transferService.GetTransfersPagedAsync(pageNumber, 20);
            return View(result);
        }

        // GET: /Transfers/Pending
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Pending()
        {
            var transfers = await _transferService.GetPendingTransfersAsync();
            return View(transfers);
        }

        // GET: /Transfers/Create
        [Authorize(Roles = "Admin,StoreManager,WarehouseStaff")]
        public async Task<IActionResult> Create()
        {
            var products = await _productService.GetAllProductsAsync();
            var locations = await _locationService.GetAllLocationsAsync();

            ViewBag.Products = products;
            ViewBag.Locations = locations;

            return View();
        }

        // POST: /Transfers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,StoreManager,WarehouseStaff")]
        public async Task<IActionResult> Create(StockTransferCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (model.FromLocationId == model.ToLocationId)
                {
                    ModelState.AddModelError("", "Source and destination locations must be different.");
                }
                else
                {
                    var user = await _userManager.GetUserAsync(User);
                    var transfer = new StockTransfer
                    {
                        ProductId = model.ProductId,
                        FromLocationId = model.FromLocationId,
                        ToLocationId = model.ToLocationId,
                        Quantity = model.Quantity,
                        Reason = model.Reason,
                        Notes = model.Notes,
                        InitiatedByUserId = user.Id
                    };

                    var result = await _transferService.CreateTransferAsync(transfer);
                    if (result)
                    {
                        TempData["Success"] = "Transfer request created successfully!";
                        return RedirectToAction(nameof(Index));
                    }
                    ModelState.AddModelError("", "Insufficient stock at source location.");
                }
            }

            var products = await _productService.GetAllProductsAsync();
            var locations = await _locationService.GetAllLocationsAsync();

            ViewBag.Products = products;
            ViewBag.Locations = locations;

            return View(model);
        }

        // POST: /Transfers/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Approve(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var result = await _transferService.ApproveTransferAsync(id, user.Id);

            if (result)
            {
                TempData["Success"] = "Transfer approved successfully!";
            }
            else
            {
                TempData["Error"] = "Failed to approve transfer.";
            }

            return RedirectToAction(nameof(Pending));
        }

        // POST: /Transfers/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,StoreManager")]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            var user = await _userManager.GetUserAsync(User);
            var result = await _transferService.RejectTransferAsync(id, user.Id, reason);

            if (result)
            {
                TempData["Success"] = "Transfer rejected.";
            }
            else
            {
                TempData["Error"] = "Failed to rejecte transfer.";
            }

            return RedirectToAction(nameof(Pending));
        }

        // POST: /Transfers/Complete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,WarehouseStaff")]
        public async Task<IActionResult> Complete(int id)
        {
            var result = await _transferService.CompleteTransferAsync(id);

            if (result)
            {
                TempData["Success"] = "Transfer completed successfully!";
            }
            else
            {
                TempData["Error"] = "Failed to complete transfer.";
            }

            return RedirectToAction(nameof(Index));
        }
    } 
}
    
