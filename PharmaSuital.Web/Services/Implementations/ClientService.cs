using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // CLIENT SERVICE IMPLEMENTATION
    // ========================================================================
    public class ClientService : IClientService
    {
        private readonly ApplicationDbContext _context;

        public ClientService(ApplicationDbContext context)
        {
            _context = context;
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
            catch
            {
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
            catch
            {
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
            catch
            {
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
    }
}
