using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // CLIENT SERVICE IMPLEMENTATION
    // ========================================================================
    public class ClientService : IClientService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ClientService> _logger;

        public ClientService(ApplicationDbContext context, ILogger<ClientService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<Client>> GetAllClientsAsync()
        {
            return await _context.Clients
                .Include(c => c.ReferredBy)
                .Where(c => c.IsActive)
                .OrderBy(c => c.LastName)
                .ThenBy(c => c.FirstName)
                .ToListAsync();
        }

        public async Task<PagedResult<Client>> GetClientsPagedAsync(int pageNumber, int pageSize, string searchTerm = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            var query = _context.Clients
                .Include(c => c.ReferredBy)
                .Where(c => c.IsActive);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(c =>
                    c.FirstName.Contains(searchTerm) ||
                    c.LastName.Contains(searchTerm) ||
                    c.Phone.Contains(searchTerm) ||
                    c.Email.Contains(searchTerm));
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderBy(c => c.LastName)
                .ThenBy(c => c.FirstName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Client>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<Client> GetClientByIdAsync(int id)
        {
            return await _context.Clients
                .Include(c => c.ReferredBy)
                .Include(c => c.Referrals)
                .Include(c => c.Sales)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<IEnumerable<Client>> SearchClientsAsync(string searchTerm)
        {
            return await _context.Clients
                .Where(c => c.IsActive &&
                    (c.FirstName.Contains(searchTerm) ||
                     c.LastName.Contains(searchTerm) ||
                     c.Phone.Contains(searchTerm) ||
                     c.Email.Contains(searchTerm)))
                .ToListAsync();
        }

        public async Task<bool> CreateClientAsync(Client client)
        {
            try
            {
                client.CreatedAt = DateTime.UtcNow;
                _context.Clients.Add(client);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Client {Phone}", client.Phone);
                return false;
            }
        }

        public async Task<bool> UpdateClientAsync(Client client)
        {
            try
            {
                client.UpdatedAt = DateTime.UtcNow;
                _context.Clients.Update(client);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update Client {ClientId}", client.Id);
                return false;
            }
        }

        public async Task<bool> DeleteClientAsync(int id)
        {
            try
            {
                var client = await _context.Clients.FindAsync(id);
                if (client == null) return false;

                client.IsActive = false;
                client.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Client {ClientId}", id);
                return false;
            }
        }

        public async Task<IEnumerable<Client>> GetClientReferralsAsync(int clientId)
        {
            return await _context.Clients
                .Where(c => c.ReferredByClientId == clientId && c.IsActive)
                .ToListAsync();
        }

        public async Task<int> GetReferralCountAsync(int clientId)
        {
            return await _context.Clients
                .CountAsync(c => c.ReferredByClientId == clientId && c.IsActive);
        }

        public async Task<IEnumerable<Sale>> GetClientPurchaseHistoryAsync(int clientId)
        {
            return await _context.Sales
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Product)
                .Where(s => s.ClientId == clientId)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();
        }

        public async Task<decimal> GetClientTotalSpendingAsync(int clientId)
        {
            return await _context.Sales
                .Where(s => s.ClientId == clientId && !s.IsReturned)
                .SumAsync(s => s.TotalAmount);
        }

        private IQueryable<Client> FilterClientsForReport(string searchTerm)
        {
            var query = _context.Clients.Where(c => c.IsActive);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(c =>
                    c.FirstName.Contains(searchTerm) ||
                    c.LastName.Contains(searchTerm) ||
                    c.Phone.Contains(searchTerm) ||
                    c.Email.Contains(searchTerm));
            }

            return query;
        }

        public async Task<PagedResult<ClientReportRowViewModel>> GetClientReportPagedAsync(int pageNumber, int pageSize, string searchTerm = null)
        {
            pageNumber = Math.Max(pageNumber, 1);
            pageSize = Math.Clamp(pageSize, 1, 200);

            var filtered = FilterClientsForReport(searchTerm);
            var totalCount = await filtered.CountAsync();

            var items = await filtered
                .OrderBy(c => c.LastName).ThenBy(c => c.FirstName)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new ClientReportRowViewModel
                {
                    ClientId = c.Id,
                    Name = c.FirstName + " " + c.LastName,
                    Phone = c.Phone,
                    TotalSpending = c.Sales.Where(s => !s.IsReturned).Sum(s => (decimal?)s.TotalAmount) ?? 0,
                    PurchaseCount = c.Sales.Count(s => !s.IsReturned),
                    LastPurchaseDate = c.Sales.Where(s => !s.IsReturned)
                        .OrderByDescending(s => s.SaleDate)
                        .Select(s => (DateTime?)s.SaleDate)
                        .FirstOrDefault(),
                    ReferralCount = c.Referrals.Count(r => r.IsActive)
                })
                .ToListAsync();

            return new PagedResult<ClientReportRowViewModel>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<(int TotalActiveClients, decimal TotalRevenue)> GetClientReportSummaryAsync(string searchTerm = null)
        {
            var clientIds = await FilterClientsForReport(searchTerm).Select(c => c.Id).ToListAsync();
            var totalRevenue = await _context.Sales
                .Where(s => s.ClientId.HasValue && clientIds.Contains(s.ClientId.Value) && !s.IsReturned)
                .SumAsync(s => s.TotalAmount);

            return (clientIds.Count, totalRevenue);
        }
    }
}
