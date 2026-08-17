using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // SALE SERVICE IMPLEMENTATION
    // ========================================================================
    public class SaleService : ISaleService
    {
        private readonly ApplicationDbContext _context;
        private readonly IStockService _stockService;

        public SaleService(ApplicationDbContext context, IStockService stockService)
        {
            _context = context;
            _stockService = stockService;
        }

        public async Task<Sale> GetSaleByIdAsync(int id)
        {
            return await _context.Sales
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Product)
                .Include(s => s.Client)
                .Include(s => s.Location)
                .Include(s => s.SoldBy)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<Sale> GetSaleByInvoiceNumberAsync(string invoiceNumber)
        {
            return await _context.Sales
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Product)
                .Include(s => s.Client)
                .FirstOrDefaultAsync(s => s.InvoiceNumber == invoiceNumber);
        }

        public async Task<IEnumerable<Sale>> GetAllSalesAsync()
        {
            return await _context.Sales
                .Include(s => s.Client)
                .Include(s => s.Location)
                .Include(s => s.SoldBy)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Sale>> GetSalesByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Sales
                .Include(s => s.SaleItems)
                .Include(s => s.Client)
                .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Sale>> GetSalesByLocationAsync(int locationId)
        {
            return await _context.Sales
                .Include(s => s.SaleItems)
                .Include(s => s.Client)
                .Where(s => s.LocationId == locationId)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();
        }

        public async Task<IEnumerable<Sale>> GetSalesByClientAsync(int clientId)
        {
            return await _context.Sales
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Product)
                .Where(s => s.ClientId == clientId)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();
        }

        public async Task<string> GenerateInvoiceNumberAsync()
        {
            var today = DateTime.UtcNow;
            var prefix = $"INV-{today:yyyyMMdd}";

            var lastInvoice = await _context.Sales
                .Where(s => s.InvoiceNumber.StartsWith(prefix))
                .OrderByDescending(s => s.InvoiceNumber)
                .FirstOrDefaultAsync();

            if (lastInvoice == null)
            {
                return $"{prefix}-0001";
            }

            var lastNumber = int.Parse(lastInvoice.InvoiceNumber.Substring(prefix.Length + 1));
            return $"{prefix}-{(lastNumber + 1):D4}";
        }

        public async Task<bool> CreateSaleAsync(Sale sale, List<SaleItemViewModel> items)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Generate invoice number
                sale.InvoiceNumber = await GenerateInvoiceNumberAsync();
                sale.SaleDate = DateTime.UtcNow;

                // Calculate totals
                decimal subTotal = 0;
                var saleItems = new List<SaleItem>();

                foreach (var item in items)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product == null) return false;

                    // Check stock availability
                    var stock = await _stockService.GetStockAsync(item.ProductId, sale.LocationId);
                    if (stock == null || stock.Quantity < item.Quantity)
                        return false;

                    var saleItem = new SaleItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice > 0 ? item.UnitPrice : product.SellingPrice,
                        Discount = item.Discount,
                        TotalPrice = (item.UnitPrice > 0 ? item.UnitPrice : product.SellingPrice) * item.Quantity - item.Discount
                    };

                    saleItems.Add(saleItem);
                    subTotal += saleItem.TotalPrice;

                    // Deduct stock (FIFO - using oldest batch first)
                    var batches = await _context.ProductBatches
                        .Where(b => b.ProductId == item.ProductId && b.RemainingQuantity > 0)
                        .OrderBy(b => b.ExpiryDate)
                        .ToListAsync();

                    int remainingQty = item.Quantity;
                    foreach (var batch in batches)
                    {
                        if (remainingQty <= 0) break;

                        int deductQty = Math.Min(batch.RemainingQuantity, remainingQty);
                        await _stockService.DeductStockAsync(item.ProductId, sale.LocationId, deductQty, batch.Id);
                        remainingQty -= deductQty;
                    }

                    if (remainingQty > 0)
                    {
                        // Deduct remaining from general stock
                        await _stockService.DeductStockAsync(item.ProductId, sale.LocationId, remainingQty);
                    }
                }

                sale.SubTotal = subTotal;
                sale.TotalAmount = subTotal + sale.TaxAmount - sale.DiscountAmount;
                sale.SaleItems = saleItems;

                _context.Sales.Add(sale);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                return false;
            }
        }

        public async Task<bool> ProcessReturnAsync(SaleReturn saleReturn)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var sale = await GetSaleByIdAsync(saleReturn.SaleId);
                if (sale == null || sale.IsReturned) return false;

                saleReturn.ReturnDate = DateTime.UtcNow;
                _context.SaleReturns.Add(saleReturn);

                // Update sale status
                sale.IsReturned = true;
                sale.ReturnedAt = DateTime.UtcNow;

                // Restore stock for returned items
                foreach (var returnItem in saleReturn.ReturnItems)
                {
                    var saleItem = sale.SaleItems.FirstOrDefault(si => si.Id == returnItem.SaleItemId);
                    if (saleItem != null)
                    {
                        await _stockService.AdjustStockAsync(
                            saleItem.ProductId,
                            sale.LocationId,
                            returnItem.QuantityReturned,
                            $"Return from Invoice: {sale.InvoiceNumber}");
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                return false;
            }
        }

        public async Task<decimal> GetTotalSalesAmountAsync(DateTime startDate, DateTime endDate)
        {
            return await _context.Sales
                .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate && !s.IsReturned)
                .SumAsync(s => s.TotalAmount);
        }

        public async Task<Dictionary<string, decimal>> GetMonthlySalesDataAsync(int year)
        {
            var sales = await _context.Sales
                .Where(s => s.SaleDate.Year == year && !s.IsReturned)
                .GroupBy(s => s.SaleDate.Month)
                .Select(g => new { Month = g.Key, Total = g.Sum(s => s.TotalAmount) })
                .ToListAsync();

            var monthNames = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            var result = new Dictionary<string, decimal>();

            for (int i = 1; i <= 12; i++)
            {
                var monthData = sales.FirstOrDefault(s => s.Month == i);
                result[monthNames[i - 1]] = monthData?.Total ?? 0;
            }

            return result;
        }

        public async Task<IEnumerable<Sale>> GetRecentSalesAsync(int count = 10)
        {
            return await _context.Sales
                .Include(s => s.Client)
                .Include(s => s.Location)
                .OrderByDescending(s => s.SaleDate)
                .Take(count)
                .ToListAsync();
        }
    }
}
