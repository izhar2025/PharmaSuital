using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // TRANSFER SERVICE IMPLEMENTATION
    // ========================================================================
    public class TransferService : ITransferService
    {
        private readonly ApplicationDbContext _context;
        private readonly IStockService _stockService;
        private readonly ILogger<TransferService> _logger;

        public TransferService(ApplicationDbContext context, IStockService stockService, ILogger<TransferService> logger)
        {
            _context = context;
            _stockService = stockService;
            _logger = logger;
        }

        public async Task<IEnumerable<StockTransfer>> GetAllTransfersAsync()
        {
            return await _context.StockTransfers
                .Include(t => t.Product)
                .Include(t => t.FromLocation)
                .Include(t => t.ToLocation)
                .Include(t => t.InitiatedBy)
                .Include(t => t.ApprovedBy)
                .OrderByDescending(t => t.InitiatedAt)
                .ToListAsync();
        }

        public async Task<PagedResult<StockTransfer>> GetTransfersPagedAsync(int pageNumber, int pageSize, string status = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            var query = _context.StockTransfers
                .Include(t => t.Product)
                .Include(t => t.FromLocation)
                .Include(t => t.ToLocation)
                .Include(t => t.InitiatedBy)
                .Include(t => t.ApprovedBy)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(t => t.Status == status);
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(t => t.InitiatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<StockTransfer>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<StockTransfer> GetTransferByIdAsync(int id)
        {
            return await _context.StockTransfers
                .Include(t => t.Product)
                .Include(t => t.FromLocation)
                .Include(t => t.ToLocation)
                .Include(t => t.InitiatedBy)
                .Include(t => t.ApprovedBy)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<IEnumerable<StockTransfer>> GetPendingTransfersAsync()
        {
            return await _context.StockTransfers
                .Include(t => t.Product)
                .Include(t => t.FromLocation)
                .Include(t => t.ToLocation)
                .Include(t => t.InitiatedBy)
                .Where(t => t.Status == "Pending")
                .OrderBy(t => t.InitiatedAt)
                .ToListAsync();
        }

        public async Task<bool> CreateTransferAsync(StockTransfer transfer)
        {
            try
            {
                // Validate stock availability
                var stock = await _stockService.GetStockAsync(transfer.ProductId, transfer.FromLocationId);
                if (stock == null || stock.Quantity < transfer.Quantity)
                    return false;

                transfer.InitiatedAt = DateTime.UtcNow;
                transfer.Status = "Pending";
                _context.StockTransfers.Add(transfer);
                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ApproveTransferAsync(int transferId, string userId)
        {
            try
            {
                var transfer = await GetTransferByIdAsync(transferId);
                if (transfer == null || transfer.Status != "Pending")
                    return false;

                transfer.Status = "Approved";
                transfer.ApprovedByUserId = userId;
                transfer.ApprovedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RejectTransferAsync(int transferId, string userId, string reason)
        {
            try
            {
                var transfer = await GetTransferByIdAsync(transferId);
                if (transfer == null || transfer.Status != "Pending")
                    return false;

                transfer.Status = "Rejected";
                transfer.ApprovedByUserId = userId;
                transfer.ApprovedAt = DateTime.UtcNow;
                transfer.Notes = reason;

                await _context.SaveChangesAsync();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> CompleteTransferAsync(int transferId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var transfer = await GetTransferByIdAsync(transferId);
                if (transfer == null || transfer.Status != "Approved")
                    return false;

                // Deduct from source location
                var deducted = await _stockService.DeductStockAsync(
                    transfer.ProductId,
                    transfer.FromLocationId,
                    transfer.Quantity);

                if (!deducted)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // Add to destination location
                var added = await _stockService.AdjustStockAsync(
                    transfer.ProductId,
                    transfer.ToLocationId,
                    transfer.Quantity,
                    $"Transfer from {transfer.FromLocation.Name}");

                if (!added)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                transfer.Status = "Completed";
                transfer.CompletedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict completing Transfer {TransferId}", transferId);
                await transaction.RollbackAsync();
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to complete Transfer {TransferId}", transferId);
                await transaction.RollbackAsync();
                return false;
            }
        }

        public async Task<Dictionary<string, int>> GetTransferStatusCountsAsync()
        {
            var grouped = await _context.StockTransfers
                .GroupBy(t => t.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            return grouped.ToDictionary(g => g.Status ?? "Unknown", g => g.Count);
        }
    }
}
