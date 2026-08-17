using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Controllers
{
    // ========================================================================
    // 10. API CONTROLLER - JSON Endpoints for AJAX
    // ========================================================================
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ApiController : ControllerBase
    {
        private readonly IProductService _productService;
        private readonly IStockService _stockService;
        private readonly IClientService _clientService;

        public ApiController(
            IProductService productService,
            IStockService stockService,
            IClientService clientService)
        {
            _productService = productService;
            _stockService = stockService;
            _clientService = clientService;
        }

        // GET: api/Api/SearchProducts?term=para
        [HttpGet("SearchProducts")]
        public async Task<IActionResult> SearchProducts(string? term, int? locationId = null)
        {
            var products = await _productService.SearchProductsAsync(term);

            var result = products.Select(p => new
            {
                p.Id,
                p.SKU,
                p.Name,
                p.GenericName,
                p.Brand,
                p.SellingPrice,
                Stock = locationId.HasValue
                    ? p.Stocks?.FirstOrDefault(s => s.LocationId == locationId)?.Quantity ?? 0
                    : p.Stocks?.Sum(s => s.Quantity) ?? 0
            });

            return Ok(result);
        }

        // GET: api/Api/GetProductStock?productId=1&locationId=2
        [HttpGet("GetProductStock")]
        public async Task<IActionResult> GetProductStock(int productId, int locationId)
        {
            var stock = await _stockService.GetStockAsync(productId, locationId);
            if (stock == null)
            {
                return Ok(new { quantity = 0 });
            }

            return Ok(new { quantity = stock.Quantity });
        }

        // GET: api/Api/SearchClients?term=john
        [HttpGet("SearchClients")]
        public async Task<IActionResult> SearchClients(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return BadRequest("Search term is required");
            }

            var clients = await _clientService.SearchClientsAsync(term);
            var result = clients.Select(c => new
            {
                c.Id,
                FullName = $"{c.FirstName} {c.LastName}",
                c.Phone,
                c.Email
            });

            return Ok(result);
        }

        // GET: api/Api/GetProductDetails/5
        [HttpGet("GetProductDetails/{id}")]
        public async Task<IActionResult> GetProductDetails(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            var totalStock = await _stockService.GetTotalStockByProductAsync(id);
            var stockByLocation = await _stockService.GetStockLevelsByLocationAsync(id);

            var result = new
            {
                product.Id,
                product.SKU,
                product.Name,
                product.GenericName,
                product.Brand,
                product.Category,
                product.SellingPrice,
                product.CostPrice,
                TotalStock = totalStock,
                StockByLocation = stockByLocation
            };

            return Ok(result);
        }
    }
}


