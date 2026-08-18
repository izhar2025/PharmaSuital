using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    public interface IClientService
    {
        Task<IEnumerable<Client>> GetAllClientsAsync();
        Task<PagedResult<Client>> GetClientsPagedAsync(int pageNumber, int pageSize, string searchTerm = null);
        Task<Client> GetClientByIdAsync(int id);
        Task<IEnumerable<Client>> SearchClientsAsync(string searchTerm);
        Task<bool> CreateClientAsync(Client client);
        Task<bool> UpdateClientAsync(Client client);
        Task<bool> DeleteClientAsync(int id);
        Task<IEnumerable<Client>> GetClientReferralsAsync(int clientId);
        Task<int> GetReferralCountAsync(int clientId);
        Task<IEnumerable<Sale>> GetClientPurchaseHistoryAsync(int clientId);
        Task<decimal> GetClientTotalSpendingAsync(int clientId);

        // Client report support (Reports/Clients) — one grouped query per page, not an N+1 loop
        // over GetClientPurchaseHistoryAsync/GetClientTotalSpendingAsync/GetReferralCountAsync.
        Task<PagedResult<ClientReportRowViewModel>> GetClientReportPagedAsync(int pageNumber, int pageSize, string searchTerm = null);
        Task<(int TotalActiveClients, decimal TotalRevenue)> GetClientReportSummaryAsync(string searchTerm = null);
    }
}
