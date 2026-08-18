using PharmaSuital.Models.Entities;

namespace PharmaSuital.Models.ViewModels
{
    // View model for the new Reports/Transfers screen — Transfers/ITransferService already exist
    // as a full feature, this just surfaces them in Reports for the first time.
    public class TransferReportViewModel
    {
        public PagedResult<StockTransfer> Transfers { get; set; }
        public Dictionary<string, int> StatusCounts { get; set; } = new();
        public string Status { get; set; }
    }
}
