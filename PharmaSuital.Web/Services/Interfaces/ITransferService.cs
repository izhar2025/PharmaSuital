using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Transfer Service Interface
    public interface ITransferService
    {
        Task<IEnumerable<StockTransfer>> GetAllTransfersAsync();
        Task<PagedResult<StockTransfer>> GetTransfersPagedAsync(int pageNumber, int pageSize, string status = null);
        Task<StockTransfer> GetTransferByIdAsync(int id);
        Task<IEnumerable<StockTransfer>> GetPendingTransfersAsync();
        Task<bool> CreateTransferAsync(StockTransfer transfer);
        Task<bool> ApproveTransferAsync(int transferId, string userId);
        Task<bool> RejectTransferAsync(int transferId, string userId, string reason);
        Task<bool> CompleteTransferAsync(int transferId);

        // Transfer report support (Reports/Transfers)
        Task<Dictionary<string, int>> GetTransferStatusCountsAsync();
    }
}
