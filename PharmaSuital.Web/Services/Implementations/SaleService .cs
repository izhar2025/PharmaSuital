using Microsoft.Data.SqlClient;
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
        private readonly ILoanService _loanService;
        private readonly IConfiguration _configuration;
        private readonly ILogger<SaleService> _logger;

        public SaleService(
            ApplicationDbContext context,
            IStockService stockService,
            ILoanService loanService,
            IConfiguration configuration,
            ILogger<SaleService> logger)
        {
            _context = context;
            _stockService = stockService;
            _loanService = loanService;
            _configuration = configuration;
            _logger = logger;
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

        public async Task<PagedResult<Sale>> GetSalesPagedAsync(int pageNumber, int pageSize, DateTime? startDate = null, DateTime? endDate = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            var query = _context.Sales
                .Include(s => s.Client)
                .Include(s => s.Location)
                .Include(s => s.SoldBy)
                .AsQueryable();

            if (startDate.HasValue && endDate.HasValue)
            {
                query = query.Where(s => s.SaleDate >= startDate.Value && s.SaleDate <= endDate.Value);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(s => s.SaleDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Sale>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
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

        private const int MaxInvoiceNumberRetries = 5;

        public async Task<(bool Success, string InvoiceNumber)> CreateSaleAsync(Sale sale, List<SaleItemViewModel> items, LoanSale loan = null)
        {
            if (items == null || items.Count == 0)
                return (false, null);

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                sale.SaleDate = DateTime.UtcNow;

                // Calculate totals. Prices are always taken from the product record, never from the
                // client-supplied item — a posted UnitPrice/TotalPrice must never be trusted.
                decimal subTotal = 0;
                var saleItems = new List<SaleItem>();

                foreach (var item in items)
                {
                    if (item.Quantity <= 0)
                    {
                        _logger.LogWarning("Rejected sale: non-positive quantity {Quantity} for Product {ProductId}", item.Quantity, item.ProductId);
                        await transaction.RollbackAsync();
                        return (false, null);
                    }

                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product == null)
                    {
                        await transaction.RollbackAsync();
                        return (false, null);
                    }

                    // Check stock availability
                    var stock = await _stockService.GetStockAsync(item.ProductId, sale.LocationId);
                    if (stock == null || stock.Quantity < item.Quantity)
                    {
                        await transaction.RollbackAsync();
                        return (false, null);
                    }

                    var lineSubtotal = product.SellingPrice * item.Quantity;
                    var discount = Math.Clamp(item.Discount, 0, lineSubtotal);
                    if (discount != item.Discount)
                    {
                        _logger.LogWarning("Clamped out-of-range discount {PostedDiscount} to {ClampedDiscount} for Product {ProductId}", item.Discount, discount, item.ProductId);
                    }

                    var saleItem = new SaleItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = product.SellingPrice,
                        Discount = discount,
                        TotalPrice = lineSubtotal - discount
                    };

                    saleItems.Add(saleItem);
                    subTotal += saleItem.TotalPrice;

                    // Deduct stock (FEFO - using nearest-expiry batch first)
                    var batches = await _context.ProductBatches
                        .Where(b => b.ProductId == item.ProductId && b.RemainingQuantity > 0)
                        .OrderBy(b => b.ExpiryDate)
                        .ToListAsync();

                    int remainingQty = item.Quantity;
                    foreach (var batch in batches)
                    {
                        if (remainingQty <= 0) break;

                        int deductQty = Math.Min(batch.RemainingQuantity, remainingQty);
                        if (!await _stockService.DeductStockAsync(item.ProductId, sale.LocationId, deductQty, batch.Id))
                        {
                            await transaction.RollbackAsync();
                            return (false, null);
                        }
                        remainingQty -= deductQty;
                    }

                    if (remainingQty > 0)
                    {
                        // Deduct remaining from general stock
                        if (!await _stockService.DeductStockAsync(item.ProductId, sale.LocationId, remainingQty))
                        {
                            await transaction.RollbackAsync();
                            return (false, null);
                        }
                    }
                }

                sale.SubTotal = subTotal;

                // Tax is always computed server-side from configuration — never trust a posted TaxAmount.
                var taxRate = _configuration.GetValue<decimal?>("AppSettings:DefaultTaxRate") ?? 0m;
                sale.TaxAmount = Math.Round(subTotal * taxRate, 2);

                // A posted DiscountAmount must fall within [0, subTotal]; anything else is rejected outright
                // rather than silently clamped, since an order-level discount is a deliberate user choice.
                if (sale.DiscountAmount < 0 || sale.DiscountAmount > subTotal)
                {
                    _logger.LogWarning("Rejected sale: DiscountAmount {DiscountAmount} out of range for SubTotal {SubTotal}", sale.DiscountAmount, subTotal);
                    await transaction.RollbackAsync();
                    return (false, null);
                }

                sale.TotalAmount = subTotal + sale.TaxAmount - sale.DiscountAmount;
                sale.SaleItems = saleItems;

                _context.Sales.Add(sale);

                // Invoice numbers are generated inside this transaction, immediately before the save that
                // persists them, so a concurrent sale can never observe/reuse the same "next" number without
                // tripping the unique index — in which case we regenerate and retry a bounded number of times.
                var saved = false;
                for (var attempt = 1; attempt <= MaxInvoiceNumberRetries && !saved; attempt++)
                {
                    sale.InvoiceNumber = await GenerateInvoiceNumberAsync();
                    try
                    {
                        await _context.SaveChangesAsync();
                        saved = true;
                    }
                    catch (DbUpdateException ex) when (attempt < MaxInvoiceNumberRetries && IsUniqueConstraintViolation(ex))
                    {
                        _logger.LogWarning(ex, "Invoice number collision on {InvoiceNumber} (attempt {Attempt}), regenerating", sale.InvoiceNumber, attempt);
                    }
                }

                if (!saved)
                {
                    await transaction.RollbackAsync();
                    return (false, null);
                }

                // If this is a loan sale, the eligibility check and loan creation happen inside this same
                // transaction, after the sale's TotalAmount is known server-side. If the client is ineligible
                // (or loan creation otherwise fails), the whole transaction — sale and stock deductions
                // included — rolls back, instead of leaving a committed sale with no loan record.
                if (loan != null)
                {
                    loan.SaleId = sale.Id;
                    loan.TotalAmount = sale.TotalAmount;

                    var createdLoan = await _loanService.CreateLoanAsync(loan);
                    if (createdLoan == null)
                    {
                        _logger.LogWarning("Rolling back sale {InvoiceNumber}: loan creation failed for Client {ClientId}", sale.InvoiceNumber, loan.ClientId);
                        await transaction.RollbackAsync();
                        return (false, null);
                    }
                }

                await transaction.CommitAsync();
                return (true, sale.InvoiceNumber);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict creating sale for Location {LocationId}", sale.LocationId);
                await transaction.RollbackAsync();
                return (false, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create sale for Location {LocationId}", sale.LocationId);
                await transaction.RollbackAsync();
                return (false, null);
            }
        }

        public async Task<FinancialReportViewModel> GetFinancialReportAsync(DateTime startDate, DateTime endDate, int? locationId = null)
        {
            var query = _context.SaleItems
                .Include(si => si.Sale)
                .Include(si => si.Batch)
                .Include(si => si.Product)
                .Where(si => si.Sale.SaleDate >= startDate && si.Sale.SaleDate <= endDate && !si.Sale.IsReturned);

            if (locationId.HasValue)
            {
                query = query.Where(si => si.Sale.LocationId == locationId.Value);
            }

            // Materialize first, then compute COGS in memory: whether a batch cost applies is a
            // per-row conditional (BatchId != null ? Batch.CostPrice : Product.CostPrice) that's
            // simpler to reason about correctly outside SQL translation, and this mirrors the
            // in-memory aggregation PdfService.ComposeSalesReportContent already does for reports.
            var rows = await query
                .Select(si => new
                {
                    si.Sale.SaleDate,
                    si.TotalPrice,
                    si.Quantity,
                    si.BatchId,
                    BatchCost = si.Batch != null ? si.Batch.CostPrice : (decimal?)null,
                    ProductCost = si.Product.CostPrice
                })
                .ToListAsync();

            decimal totalRevenue = 0, totalCogs = 0;
            var estimatedCount = 0;
            var monthlyBuckets = new SortedDictionary<DateTime, (string Label, decimal Revenue, decimal Cogs)>();

            foreach (var row in rows)
            {
                var usedBatchCost = row.BatchId.HasValue && row.BatchCost.HasValue;
                var cogs = usedBatchCost ? row.Quantity * row.BatchCost!.Value : row.Quantity * row.ProductCost;
                if (!usedBatchCost)
                {
                    estimatedCount++;
                }

                totalRevenue += row.TotalPrice;
                totalCogs += cogs;

                var monthKey = new DateTime(row.SaleDate.Year, row.SaleDate.Month, 1);
                if (!monthlyBuckets.TryGetValue(monthKey, out var bucket))
                {
                    bucket = (monthKey.ToString("MMM yyyy"), 0, 0);
                }
                bucket.Revenue += row.TotalPrice;
                bucket.Cogs += cogs;
                monthlyBuckets[monthKey] = bucket;
            }

            var monthlyRevenue = new Dictionary<string, decimal>();
            var monthlyCogs = new Dictionary<string, decimal>();
            foreach (var bucket in monthlyBuckets.Values)
            {
                monthlyRevenue[bucket.Label] = bucket.Revenue;
                monthlyCogs[bucket.Label] = bucket.Cogs;
            }

            return new FinancialReportViewModel
            {
                TotalRevenue = totalRevenue,
                TotalCogs = totalCogs,
                EstimatedCostLineCount = estimatedCount,
                MonthlyRevenue = monthlyRevenue,
                MonthlyCogs = monthlyCogs
            };
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException ex)
        {
            return ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2601 || sqlEx.Number == 2627);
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
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict processing return for Sale {SaleId}", saleReturn.SaleId);
                await transaction.RollbackAsync();
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process return for Sale {SaleId}", saleReturn.SaleId);
                await transaction.RollbackAsync();
                return false;
            }
        }

        public async Task<decimal> GetTotalSalesAmountAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null)
        {
            var query = FilterSalesForReport(startDate, endDate, locationId, category);
            return await query.SumAsync(s => s.TotalAmount);
        }

        // Shared filter base for the Sales report: date range + optional location + optional
        // product-category (via any line item on the sale), excluding returned sales.
        private IQueryable<Sale> FilterSalesForReport(DateTime startDate, DateTime endDate, int? locationId, string category)
        {
            var query = _context.Sales
                .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate && !s.IsReturned);

            if (locationId.HasValue)
            {
                query = query.Where(s => s.LocationId == locationId.Value);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(s => s.SaleItems.Any(si => si.Product.Category == category));
            }

            return query;
        }

        public async Task<PagedResult<Sale>> GetSalesReportPagedAsync(int pageNumber, int pageSize, DateTime startDate, DateTime endDate, int? locationId = null, string category = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            // Filter (which may need SaleItems.Product for the category predicate) then bring in the
            // display-only Includes separately so the count query stays cheap.
            var filtered = FilterSalesForReport(startDate, endDate, locationId, category);
            var totalCount = await filtered.CountAsync();

            var items = await filtered
                .Include(s => s.Client)
                .Include(s => s.Location)
                .Include(s => s.SoldBy)
                .Include(s => s.SaleItems)
                .OrderByDescending(s => s.SaleDate)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Sale>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<int> GetReturnsCountAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null)
        {
            var query = _context.Sales
                .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate && s.IsReturned);

            if (locationId.HasValue)
            {
                query = query.Where(s => s.LocationId == locationId.Value);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(s => s.SaleItems.Any(si => si.Product.Category == category));
            }

            return await query.CountAsync();
        }

        public async Task<Dictionary<string, decimal>> GetSalesTrendAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null)
        {
            var sales = await FilterSalesForReport(startDate, endDate, locationId, category)
                .Select(s => new { s.SaleDate, s.TotalAmount })
                .ToListAsync();

            var result = new Dictionary<string, decimal>();
            for (var day = startDate.Date; day <= endDate.Date; day = day.AddDays(1))
            {
                var label = day.ToString("MMM dd");
                result[label] = sales.Where(s => s.SaleDate.Date == day).Sum(s => s.TotalAmount);
            }
            return result;
        }

        public async Task<Dictionary<string, int>> GetSalesTrendCountsAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null)
        {
            var sales = await FilterSalesForReport(startDate, endDate, locationId, category)
                .Select(s => s.SaleDate)
                .ToListAsync();

            var result = new Dictionary<string, int>();
            for (var day = startDate.Date; day <= endDate.Date; day = day.AddDays(1))
            {
                var label = day.ToString("MMM dd");
                result[label] = sales.Count(d => d.Date == day);
            }
            return result;
        }

        public async Task<Dictionary<string, decimal>> GetPaymentMethodTotalsAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null)
        {
            var grouped = await FilterSalesForReport(startDate, endDate, locationId, category)
                .GroupBy(s => s.PaymentMethod)
                .Select(g => new { Method = g.Key, Total = g.Sum(s => s.TotalAmount) })
                .ToListAsync();

            return grouped.ToDictionary(g => g.Method ?? "Unknown", g => g.Total);
        }

        public async Task<Dictionary<string, decimal>> GetLocationTotalsAsync(DateTime startDate, DateTime endDate, string category = null)
        {
            var grouped = await FilterSalesForReport(startDate, endDate, null, category)
                .Include(s => s.Location)
                .GroupBy(s => s.Location.Name)
                .Select(g => new { Location = g.Key, Total = g.Sum(s => s.TotalAmount) })
                .ToListAsync();

            return grouped.ToDictionary(g => g.Location ?? "Unknown", g => g.Total);
        }

        public async Task<IEnumerable<TopProductViewModel>> GetTopSellingProductsAsync(DateTime startDate, DateTime endDate, int? locationId = null, string category = null, int count = 5)
        {
            var query = _context.SaleItems
                .Include(si => si.Sale)
                .Include(si => si.Product)
                .Where(si => si.Sale.SaleDate >= startDate && si.Sale.SaleDate <= endDate && !si.Sale.IsReturned);

            if (locationId.HasValue)
            {
                query = query.Where(si => si.Sale.LocationId == locationId.Value);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(si => si.Product.Category == category);
            }

            return await query
                .GroupBy(si => new { si.ProductId, si.Product.Name })
                .Select(g => new TopProductViewModel
                {
                    ProductName = g.Key.Name,
                    UnitsSold = g.Sum(si => si.Quantity),
                    Revenue = g.Sum(si => si.TotalPrice)
                })
                .OrderByDescending(p => p.Revenue)
                .Take(count)
                .ToListAsync();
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
