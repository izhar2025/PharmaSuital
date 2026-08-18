namespace PharmaSuital.Models.ViewModels
{
    // View model for the new Reports/Clients screen — replaces the dead "Client Reports" card in
    // Reports/Index.cshtml and the IReportService.GenerateClientReportAsync stub.
    public class ClientReportViewModel
    {
        public PagedResult<ClientReportRowViewModel> Clients { get; set; }
        public decimal TotalRevenueFromClients { get; set; }
        public int TotalActiveClients { get; set; }
        public string SearchTerm { get; set; }
    }

    public class ClientReportRowViewModel
    {
        public int ClientId { get; set; }
        public string Name { get; set; }
        public string Phone { get; set; }
        public decimal TotalSpending { get; set; }
        public int PurchaseCount { get; set; }
        public DateTime? LastPurchaseDate { get; set; }
        public int ReferralCount { get; set; }
    }
}
