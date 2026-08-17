using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 3. PRODUCTS CONTROLLER - Product Management
    // ========================================================================
    [Authorize]
    public class ProductsController : Controller
    {
        private readonly IProductService _productService;
        private readonly IStockService _stockService;

        public ProductsController(IProductService productService, IStockService stockService)
        {
            _productService = productService;
            _stockService = stockService;
        }

        // GET: /Products
        public async Task<IActionResult> Index(string searchTerm)
        {
            IEnumerable<Product> products;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                products = await _productService.SearchProductsAsync(searchTerm);
                ViewBag.SearchTerm = searchTerm;
            }
            else
            {
                products = await _productService.GetAllProductsAsync();
            }

            return View(products);
        }

        // GET: /Products/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var batches = await _productService.GetBatchesByProductIdAsync(id);
            var stockLevels = await _stockService.GetStockLevelsByLocationAsync(id);
            var totalStock = await _stockService.GetTotalStockByProductAsync(id);

            var viewModel = new ProductViewModel
            {
                Product = product,
                Batches = batches.ToList(),
                StockByLocation = stockLevels,
                TotalStock = totalStock
            };

            return View(viewModel);
        }

        // GET: /Products/Create
        [Authorize(Roles = "Admin,Pharmacist")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Create(Product product)
        {
            ModelState.Remove("Stocks");
            ModelState.Remove("Batches");
            ModelState.Remove("SaleItems");
            if (ModelState.IsValid)
            {
                var result = await _productService.CreateProductAsync(product);
                if (result)
                {
                    TempData["Success"] = "Product created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Product with this SKU already exists.");
            }
            return View(product);
        }

        // GET: /Products/Edit/5
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // POST: /Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Pharmacist")]
        public async Task<IActionResult> Edit(int id, Product product)
        {
            if (id != product.Id)
            {
                return NotFound();
            }
            ModelState.Remove("Stocks");
            ModelState.Remove("Batches");
            ModelState.Remove("SaleItems");
            if (ModelState.IsValid)
            {
                var result = await _productService.UpdateProductAsync(product);
                if (result)
                {
                    TempData["Success"] = "Product updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError("", "Failed to update product.");
            }
            return View(product);
        }

        // POST: /Products/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _productService.DeleteProductAsync(id);
            if (result)
            {
                TempData["Success"] = "Product deleted successfully!";
            }
            else
            {
                TempData["Error"] = "Failed to delete product.";
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Products/LowStock
        public async Task<IActionResult> LowStock()
        {
            var products = await _productService.GetLowStockProductsAsync();
            return View(products);
        }

        // GET: /Products/Expiring
        public async Task<IActionResult> Expiring(int days = 90)
        {
            var batches = await _productService.GetExpiringBatchesAsync(days);
            ViewBag.Days = days;
            return View(batches);
        }

        // GET: /Products/AddBatch/5
        [Authorize(Roles = "Admin,WarehouseStaff")]
        public async Task<IActionResult> AddBatch(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var batch = new ProductBatch
            {
                ProductId = id,
                ManufactureDate = DateTime.Now,
                ExpiryDate = DateTime.Now.AddYears(2)
            };

            ViewBag.Product = product;
            return View(batch);
        }

        // POST: /Products/AddBatch
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,WarehouseStaff")]
        public async Task<IActionResult> AddBatch(ProductBatch batch)
        {
            if (ModelState.IsValid)
            {
                var result = await _productService.AddBatchAsync(batch);
                if (result)
                {
                    TempData["Success"] = "Batch added successfully!";
                    return RedirectToAction("Details", new { id = batch.ProductId });
                }
                ModelState.AddModelError("", "Failed to add batch.");
            }

            var product = await _productService.GetProductByIdAsync(batch.ProductId);
            ViewBag.Product = product;
            return View(batch);
        }
    }

}
