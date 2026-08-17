using PharmaSuital.Models.Entities;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Transfer Service Interface
    public interface ITransferService
    {
        Task<IEnumerable<StockTransfer>> GetAllTransfersAsync();
        Task<StockTransfer> GetTransferByIdAsync(int id);
        Task<IEnumerable<StockTransfer>> GetPendingTransfersAsync();
        Task<bool> CreateTransferAsync(StockTransfer transfer);
        Task<bool> ApproveTransferAsync(int transferId, string userId);
        Task<bool> RejectTransferAsync(int transferId, string userId, string reason);
        Task<bool> CompleteTransferAsync(int transferId);
    }
}
