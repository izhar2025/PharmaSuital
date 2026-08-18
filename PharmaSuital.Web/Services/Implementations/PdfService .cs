using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Models.ViewModels;
using PharmaSuital.Web.Services.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // COMPLETE PDF SERVICE IMPLEMENTATION
    // ========================================================================
    public class PdfService : IPdfService
    {
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public PdfService(IConfiguration configuration, ApplicationDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        // ====================================================================
        // 1. INVOICE PDF GENERATION
        // ====================================================================
        public async Task<byte[]> GenerateInvoicePdfAsync(Sale sale)
        {
            // Ensure sale data is loaded
            if (sale.SaleItems == null || !sale.SaleItems.Any())
            {
                sale = await _context.Sales
                    .Include(s => s.SaleItems)
                        .ThenInclude(si => si.Product)
                    .Include(s => s.Client)
                    .Include(s => s.Location)
                    .Include(s => s.SoldBy)
                    .FirstOrDefaultAsync(s => s.Id == sale.Id);
            }

            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";
            var companyAddress = _configuration["AppSettings:CompanyAddress"] ?? "";
            var companyPhone = _configuration["AppSettings:CompanyPhone"] ?? "";
            var companyEmail = _configuration["AppSettings:CompanyEmail"] ?? "";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Element(c => ComposeInvoiceHeader(c, sale, companyName, companyAddress, companyPhone, companyEmail));
                    page.Content().Element(c => ComposeInvoiceContent(c, sale));
                    page.Footer().Element(c => ComposeInvoiceFooter(c, sale));
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        private void ComposeInvoiceHeader(IContainer container, Sale sale, string companyName, string address, string phone, string email)
        {
            container.Column(column =>
            {
                column.Item().Background(Colors.Blue.Darken2).Padding(10).Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(companyName).FontSize(20).Bold().FontColor(Colors.White);
                        col.Item().Text(address).FontSize(9).FontColor(Colors.Grey.Lighten2);
                    });

                    row.RelativeItem().Column(col =>
                    {
                        col.Item().AlignRight().Text("SALES INVOICE").FontSize(20).Bold().FontColor(Colors.White);
                    });
                });

                column.Item().PaddingTop(5).Row(row =>
                {
                    row.RelativeItem().Text($"Phone: {phone}").FontSize(9);
                    row.RelativeItem().AlignRight().Text($"Email: {email}").FontSize(9);
                });

                column.Item().PaddingTop(10).PaddingBottom(10).LineHorizontal(1).LineColor(Colors.Grey.Medium);
            });
        }

        private void ComposeInvoiceContent(IContainer container, Sale sale)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Invoice Details").Bold().FontSize(12);
                        col.Item().PaddingTop(5).Text($"Invoice #: {sale.InvoiceNumber}").FontSize(9);
                        col.Item().Text($"Date: {sale.SaleDate:dd MMM yyyy hh:mm tt}").FontSize(9);
                        col.Item().Text($"Location: {sale.Location?.Name ?? "N/A"}").FontSize(9);
                        col.Item().Text($"Payment: {sale.PaymentMethod}").FontSize(9);
                    });

                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Customer Information").Bold().FontSize(12);
                        if (sale.Client != null)
                        {
                            col.Item().PaddingTop(5).Text($"Name: {sale.Client.FirstName} {sale.Client.LastName}").FontSize(9);
                            col.Item().Text($"Phone: {sale.Client.Phone}").FontSize(9);
                        }
                        else
                        {
                            col.Item().PaddingTop(5).Text("Walk-in Customer").FontSize(9).Italic();
                        }
                    });
                });

                column.Item().PaddingTop(20);

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(30);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(1.5f);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(CellStyle).Background(Colors.Grey.Lighten2).Text("#").Bold();
                        header.Cell().Element(CellStyle).Background(Colors.Grey.Lighten2).Text("Product").Bold();
                        header.Cell().Element(CellStyle).Background(Colors.Grey.Lighten2).Text("Qty").Bold();
                        header.Cell().Element(CellStyle).Background(Colors.Grey.Lighten2).Text("Unit Price").Bold();
                        header.Cell().Element(CellStyle).Background(Colors.Grey.Lighten2).Text("Total").Bold();

                        static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingVertical(5).PaddingHorizontal(3);
                    });

                    int itemNumber = 1;
                    foreach (var item in sale.SaleItems)
                    {
                        table.Cell().Element(CellStyle).Text(itemNumber.ToString());
                        table.Cell().Element(CellStyle).Text(item.Product?.Name ?? "N/A");
                        table.Cell().Element(CellStyle).AlignCenter().Text(item.Quantity.ToString());
                        table.Cell().Element(CellStyle).AlignRight().Text($"${item.UnitPrice:F2}");
                        table.Cell().Element(CellStyle).AlignRight().Text($"${item.TotalPrice:F2}").Bold();
                        itemNumber++;

                        static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5).PaddingHorizontal(3);
                    }
                });

                column.Item().PaddingTop(15);

                column.Item().AlignRight().Width(250).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    table.Cell().Element(TotalCellStyle).Text("Subtotal:");
                    table.Cell().Element(TotalCellStyle).AlignRight().Text($"${sale.SubTotal:F2}");

                    table.Cell().Element(TotalCellStyle).Text("Tax:");
                    table.Cell().Element(TotalCellStyle).AlignRight().Text($"${sale.TaxAmount:F2}");

                    if (sale.DiscountAmount > 0)
                    {
                        table.Cell().Element(TotalCellStyle).Text("Discount:");
                        table.Cell().Element(TotalCellStyle).AlignRight().Text($"-${sale.DiscountAmount:F2}").FontColor(Colors.Red.Medium);
                    }

                    table.Cell().Element(TotalCellStyleBold).Background(Colors.Blue.Lighten4).Text("TOTAL:");
                    table.Cell().Element(TotalCellStyleBold).Background(Colors.Blue.Lighten4).AlignRight().Text($"${sale.TotalAmount:F2}");

                    static IContainer TotalCellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(5);
                    static IContainer TotalCellStyleBold(IContainer c) => c.BorderBottom(2).BorderColor(Colors.Blue.Medium).PaddingVertical(7);
                });
            });
        }

        private void ComposeInvoiceFooter(IContainer container, Sale sale)
        {
            container.Column(column =>
            {
                column.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Medium);

                column.Item().PaddingTop(10).Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("Thank you for your business!").FontSize(10).Bold();
                    });

                    row.RelativeItem().AlignRight().Column(col =>
                    {
                        col.Item().Text($"Served by: {sale.SoldBy?.FirstName} {sale.SoldBy?.LastName}").FontSize(8);
                        col.Item().Text($"Printed: {DateTime.UtcNow:dd MMM yyyy hh:mm tt}").FontSize(8);
                    });
                });
            });
        }

        // ====================================================================
        // 2. SALES REPORT PDF
        // ====================================================================
        public async Task<byte[]> GenerateSalesReportPdfAsync(DateTime startDate, DateTime endDate)
        {
            var sales = await _context.Sales
                .Include(s => s.Client)
                .Include(s => s.Location)
                .Include(s => s.SaleItems)
                .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate && !s.IsReturned)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text("Sales Report").FontSize(14).Bold();
                        column.Item().AlignCenter().Text($"Period: {startDate:dd MMM yyyy} - {endDate:dd MMM yyyy}").FontSize(10);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(15).Element(c => ComposeSalesReportContent(c, sales, startDate, endDate));

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        private void ComposeSalesReportContent(IContainer container, List<Sale> sales, DateTime startDate, DateTime endDate)
        {
            container.Column(column =>
            {
                // Summary
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text($"Total Transactions: {sales.Count}").Bold();
                    row.RelativeItem().AlignRight().Text($"Total Amount: ${sales.Sum(s => s.TotalAmount):F2}").Bold().FontSize(11);
                });

                column.Item().PaddingTop(15);

                // Sales Table
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(1.5f);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("Invoice #");
                        header.Cell().Element(HeaderStyle).Text("Date");
                        header.Cell().Element(HeaderStyle).Text("Customer");
                        header.Cell().Element(HeaderStyle).Text("Location");
                        header.Cell().Element(HeaderStyle).Text("Items");
                        header.Cell().Element(HeaderStyle).Text("Subtotal");
                        header.Cell().Element(HeaderStyle).Text("Tax");
                        header.Cell().Element(HeaderStyle).Text("Total");

                        static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).BorderBottom(1);
                    });

                    foreach (var sale in sales)
                    {
                        table.Cell().Element(CellStyle).Text(sale.InvoiceNumber);
                        table.Cell().Element(CellStyle).Text(sale.SaleDate.ToString("dd MMM yyyy"));
                        table.Cell().Element(CellStyle).Text(sale.Client != null ? $"{sale.Client.FirstName} {sale.Client.LastName}" : "Walk-in");
                        table.Cell().Element(CellStyle).Text(sale.Location?.Name ?? "N/A");
                        table.Cell().Element(CellStyle).AlignCenter().Text(sale.SaleItems?.Count.ToString() ?? "0");
                        table.Cell().Element(CellStyle).AlignRight().Text($"${sale.SubTotal:F2}");
                        table.Cell().Element(CellStyle).AlignRight().Text($"${sale.TaxAmount:F2}");
                        table.Cell().Element(CellStyle).AlignRight().Text($"${sale.TotalAmount:F2}").Bold();

                        static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                    }
                });
            });
        }

        // ====================================================================
        // 3. STOCK REPORT PDF
        // ====================================================================
        public async Task<byte[]> GenerateStockReportAsync(int? locationId = null)
        {
            var query = _context.Stocks
                .Include(s => s.Product)
                .Include(s => s.Location)
                .Include(s => s.Batch)
                .AsQueryable();

            if (locationId.HasValue)
            {
                query = query.Where(s => s.LocationId == locationId.Value);
            }

            var stocks = await query
                .OrderBy(s => s.Location.Name)
                .ThenBy(s => s.Product.Name)
                .ToListAsync();

            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";
            var locationName = locationId.HasValue
                ? (await _context.Locations.FindAsync(locationId.Value))?.Name ?? "All Locations"
                : "All Locations";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text("Stock Report").FontSize(14).Bold();
                        column.Item().AlignCenter().Text($"Location: {locationName}").FontSize(10);
                        column.Item().AlignCenter().Text($"Generated: {DateTime.UtcNow:dd MMM yyyy hh:mm tt}").FontSize(9);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(15).Element(c => ComposeStockReportContent(c, stocks));

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        private void ComposeStockReportContent(IContainer container, List<Stock> stocks)
        {
            container.Column(column =>
            {
                column.Item().Text($"Total Items: {stocks.Count} | Total Quantity: {stocks.Sum(s => s.Quantity)}").Bold();
                column.Item().PaddingTop(10);

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(2);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("SKU");
                        header.Cell().Element(HeaderStyle).Text("Product Name");
                        header.Cell().Element(HeaderStyle).Text("Location");
                        header.Cell().Element(HeaderStyle).Text("Batch");
                        header.Cell().Element(HeaderStyle).Text("Quantity");
                        header.Cell().Element(HeaderStyle).Text("Expiry Date");

                        static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).BorderBottom(1);
                    });

                    foreach (var stock in stocks)
                    {
                        var expiryColor = stock.Batch != null && stock.Batch.DaysUntilExpiry < 30
                            ? Colors.Red.Medium
                            : Colors.Black;

                        table.Cell().Element(CellStyle).Text(stock.Product?.SKU ?? "N/A");
                        table.Cell().Element(CellStyle).Text(stock.Product?.Name ?? "N/A");
                        table.Cell().Element(CellStyle).Text(stock.Location?.Name ?? "N/A");
                        table.Cell().Element(CellStyle).Text(stock.Batch?.BatchNumber ?? "-");
                        table.Cell().Element(CellStyle).AlignCenter().Text(stock.Quantity.ToString());
                        table.Cell().Element(CellStyle).Text(stock.Batch?.ExpiryDate.ToString("dd MMM yyyy") ?? "-").FontColor(expiryColor);

                        static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                    }
                });
            });
        }

        // ====================================================================
        // 4. EXPIRY REPORT PDF
        // ====================================================================
        public async Task<byte[]> GenerateExpiryReportAsync(int days = 90)
        {
            var targetDate = DateTime.UtcNow.AddDays(days);
            var expiringBatches = await _context.ProductBatches
                .Include(b => b.Product)
                .Include(b => b.Stocks)
                    .ThenInclude(s => s.Location)
                .Where(b => b.ExpiryDate <= targetDate &&
                           b.ExpiryDate > DateTime.UtcNow &&
                           b.RemainingQuantity > 0)
                .OrderBy(b => b.ExpiryDate)
                .ToListAsync();

            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text("Expiry Report").FontSize(14).Bold();
                        column.Item().AlignCenter().Text($"Products expiring within {days} days").FontSize(10);
                        column.Item().AlignCenter().Text($"Generated: {DateTime.UtcNow:dd MMM yyyy}").FontSize(9);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(15).Element(c => ComposeExpiryReportContent(c, expiringBatches));

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        private void ComposeExpiryReportContent(IContainer container, List<ProductBatch> batches)
        {
            container.Column(column =>
            {
                column.Item().Text($"Total Expiring Items: {batches.Count}").Bold();
                column.Item().PaddingTop(10);

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(3);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1.5f);
                        columns.RelativeColumn(1.5f);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderStyle).Text("Product");
                        header.Cell().Element(HeaderStyle).Text("Batch Number");
                        header.Cell().Element(HeaderStyle).Text("Expiry Date");
                        header.Cell().Element(HeaderStyle).Text("Days Left");
                        header.Cell().Element(HeaderStyle).Text("Quantity");

                        static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).BorderBottom(1);
                    });

                    foreach (var batch in batches)
                    {
                        var daysLeft = batch.DaysUntilExpiry;
                        var urgencyColor = daysLeft <= 7 ? Colors.Red.Medium :
                                         daysLeft <= 30 ? Colors.Orange.Medium :
                                         Colors.Black;

                        table.Cell().Element(CellStyle).Text(batch.Product?.Name ?? "N/A");
                        table.Cell().Element(CellStyle).Text(batch.BatchNumber);
                        table.Cell().Element(CellStyle).Text(batch.ExpiryDate.ToString("dd MMM yyyy")).FontColor(urgencyColor);
                        table.Cell().Element(CellStyle).AlignCenter().Text(daysLeft.ToString()).FontColor(urgencyColor).Bold();
                        table.Cell().Element(CellStyle).AlignCenter().Text(batch.RemainingQuantity.ToString());

                        static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                    }
                });
            });
        }

        // ====================================================================
        // 5. CLIENT REPORT PDF
        // ====================================================================
        public async Task<byte[]> GenerateClientReportPdfAsync()
        {
            var clients = await _context.Clients
                .Where(c => c.IsActive)
                .Select(c => new
                {
                    Name = c.FirstName + " " + c.LastName,
                    c.Phone,
                    TotalSpending = c.Sales.Where(s => !s.IsReturned).Sum(s => (decimal?)s.TotalAmount) ?? 0,
                    PurchaseCount = c.Sales.Count(s => !s.IsReturned),
                    LastPurchaseDate = c.Sales.Where(s => !s.IsReturned)
                        .OrderByDescending(s => s.SaleDate)
                        .Select(s => (DateTime?)s.SaleDate)
                        .FirstOrDefault(),
                    ReferralCount = c.Referrals.Count(r => r.IsActive)
                })
                .OrderByDescending(c => c.TotalSpending)
                .ToListAsync();

            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text("Client Report").FontSize(14).Bold();
                        column.Item().AlignCenter().Text($"Generated: {DateTime.UtcNow:dd MMM yyyy hh:mm tt}").FontSize(9);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(15).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderStyle).Text("Client");
                            header.Cell().Element(HeaderStyle).Text("Phone");
                            header.Cell().Element(HeaderStyle).Text("Total Spending");
                            header.Cell().Element(HeaderStyle).Text("Purchases");
                            header.Cell().Element(HeaderStyle).Text("Last Purchase");
                            header.Cell().Element(HeaderStyle).Text("Referrals");

                            static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).BorderBottom(1);
                        });

                        foreach (var client in clients)
                        {
                            table.Cell().Element(CellStyle).Text(client.Name);
                            table.Cell().Element(CellStyle).Text(client.Phone);
                            table.Cell().Element(CellStyle).AlignRight().Text($"${client.TotalSpending:F2}");
                            table.Cell().Element(CellStyle).AlignCenter().Text(client.PurchaseCount.ToString());
                            table.Cell().Element(CellStyle).Text(client.LastPurchaseDate?.ToString("dd MMM yyyy") ?? "Never");
                            table.Cell().Element(CellStyle).AlignCenter().Text(client.ReferralCount.ToString());

                            static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                        }
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        // ====================================================================
        // 6. LOAN REPORT PDF
        // ====================================================================
        public async Task<byte[]> GenerateLoanReportPdfAsync(string status = null)
        {
            var query = _context.LoanSales
                .Include(l => l.Client)
                .Include(l => l.Sale)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(l => l.Status == status);
            }

            var loans = await query.OrderByDescending(l => l.LoanDate).ToListAsync();

            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text("Loan Report").FontSize(14).Bold();
                        if (!string.IsNullOrWhiteSpace(status))
                        {
                            column.Item().AlignCenter().Text($"Status: {status}").FontSize(10);
                        }
                        column.Item().AlignCenter().Text($"Generated: {DateTime.UtcNow:dd MMM yyyy hh:mm tt}").FontSize(9);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(15).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderStyle).Text("Client");
                            header.Cell().Element(HeaderStyle).Text("Invoice #");
                            header.Cell().Element(HeaderStyle).Text("Total");
                            header.Cell().Element(HeaderStyle).Text("Paid");
                            header.Cell().Element(HeaderStyle).Text("Remaining");
                            header.Cell().Element(HeaderStyle).Text("Due Date");
                            header.Cell().Element(HeaderStyle).Text("Status");

                            static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).BorderBottom(1);
                        });

                        foreach (var loan in loans)
                        {
                            table.Cell().Element(CellStyle).Text($"{loan.Client?.FirstName} {loan.Client?.LastName}");
                            table.Cell().Element(CellStyle).Text(loan.Sale?.InvoiceNumber ?? "N/A");
                            table.Cell().Element(CellStyle).AlignRight().Text($"${loan.TotalAmount:F2}");
                            table.Cell().Element(CellStyle).AlignRight().Text($"${loan.PaidAmount:F2}");
                            table.Cell().Element(CellStyle).AlignRight().Text($"${loan.RemainingAmount:F2}");
                            table.Cell().Element(CellStyle).Text(loan.DueDate?.ToString("dd MMM yyyy") ?? "N/A");
                            table.Cell().Element(CellStyle).Text(loan.Status);

                            static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                        }
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        // ====================================================================
        // 7. TRANSFER REPORT PDF
        // ====================================================================
        public async Task<byte[]> GenerateTransferReportPdfAsync(string status = null)
        {
            var query = _context.StockTransfers
                .Include(t => t.Product)
                .Include(t => t.FromLocation)
                .Include(t => t.ToLocation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(t => t.Status == status);
            }

            var transfers = await query.OrderByDescending(t => t.InitiatedAt).ToListAsync();

            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text("Transfer Report").FontSize(14).Bold();
                        if (!string.IsNullOrWhiteSpace(status))
                        {
                            column.Item().AlignCenter().Text($"Status: {status}").FontSize(10);
                        }
                        column.Item().AlignCenter().Text($"Generated: {DateTime.UtcNow:dd MMM yyyy hh:mm tt}").FontSize(9);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(15).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderStyle).Text("Product");
                            header.Cell().Element(HeaderStyle).Text("From");
                            header.Cell().Element(HeaderStyle).Text("To");
                            header.Cell().Element(HeaderStyle).Text("Qty");
                            header.Cell().Element(HeaderStyle).Text("Status");
                            header.Cell().Element(HeaderStyle).Text("Initiated");

                            static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).BorderBottom(1);
                        });

                        foreach (var transfer in transfers)
                        {
                            table.Cell().Element(CellStyle).Text(transfer.Product?.Name ?? "N/A");
                            table.Cell().Element(CellStyle).Text(transfer.FromLocation?.Name ?? "N/A");
                            table.Cell().Element(CellStyle).Text(transfer.ToLocation?.Name ?? "N/A");
                            table.Cell().Element(CellStyle).AlignCenter().Text(transfer.Quantity.ToString());
                            table.Cell().Element(CellStyle).Text(transfer.Status);
                            table.Cell().Element(CellStyle).Text(transfer.InitiatedAt.ToString("dd MMM yyyy"));

                            static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                        }
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        // ====================================================================
        // 8. FINANCIAL (PROFIT & LOSS) REPORT PDF
        // ====================================================================
        public async Task<byte[]> GenerateFinancialReportPdfAsync(FinancialReportViewModel report, DateTime startDate, DateTime endDate)
        {
            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text("Financial Report").FontSize(14).Bold();
                        column.Item().AlignCenter().Text($"Period: {startDate:dd MMM yyyy} - {endDate:dd MMM yyyy}").FontSize(10);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(20).Column(column =>
                    {
                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });

                            table.Cell().Element(TotalCellStyle).Text("Total Revenue:");
                            table.Cell().Element(TotalCellStyle).AlignRight().Text($"${report.TotalRevenue:F2}");

                            table.Cell().Element(TotalCellStyle).Text("Cost of Goods Sold:");
                            table.Cell().Element(TotalCellStyle).AlignRight().Text($"${report.TotalCogs:F2}");

                            table.Cell().Element(TotalCellStyleBold).Background(Colors.Blue.Lighten4).Text("Gross Margin:");
                            table.Cell().Element(TotalCellStyleBold).Background(Colors.Blue.Lighten4).AlignRight().Text($"${report.GrossMargin:F2} ({report.MarginPercent:P1})");

                            static IContainer TotalCellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).PaddingVertical(5);
                            static IContainer TotalCellStyleBold(IContainer c) => c.BorderBottom(2).BorderColor(Colors.Blue.Medium).PaddingVertical(7);
                        });

                        if (report.EstimatedCostLineCount > 0)
                        {
                            column.Item().PaddingTop(10).Text(
                                $"Note: {report.EstimatedCostLineCount} sale line item(s) used estimated product cost " +
                                "(no batch cost was recorded), since the sale drew from general stock rather than a specific batch.")
                                .FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
                        }

                        column.Item().PaddingTop(20).Text("Monthly Breakdown").Bold().FontSize(12);
                        column.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderStyle).Text("Month");
                                header.Cell().Element(HeaderStyle).Text("Revenue");
                                header.Cell().Element(HeaderStyle).Text("COGS");
                                header.Cell().Element(HeaderStyle).Text("Margin");

                                static IContainer HeaderStyle(IContainer c) => c.Background(Colors.Grey.Lighten2).Padding(5).BorderBottom(1);
                            });

                            foreach (var month in report.MonthlyRevenue.Keys)
                            {
                                var revenue = report.MonthlyRevenue[month];
                                var cogs = report.MonthlyCogs.GetValueOrDefault(month);
                                var margin = revenue - cogs;

                                table.Cell().Element(CellStyle).Text(month);
                                table.Cell().Element(CellStyle).AlignRight().Text($"${revenue:F2}");
                                table.Cell().Element(CellStyle).AlignRight().Text($"${cogs:F2}");
                                table.Cell().Element(CellStyle).AlignRight().Text($"${margin:F2}");

                                static IContainer CellStyle(IContainer c) => c.BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5);
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }

        // ====================================================================
        // 9. GENERIC REPORT PDF (Placeholder for custom reports)
        // ====================================================================
        public async Task<byte[]> GenerateReportPdfAsync(string title, object data)
        {
            var companyName = _configuration["AppSettings:CompanyName"] ?? "PharmaSuital";

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text(companyName).FontSize(18).Bold();
                        column.Item().AlignCenter().Text(title).FontSize(14).Bold();
                        column.Item().AlignCenter().Text($"Generated: {DateTime.UtcNow:dd MMM yyyy hh:mm tt}").FontSize(9);
                        column.Item().PaddingTop(10).LineHorizontal(2);
                    });

                    page.Content().PaddingTop(20).Text(data?.ToString() ?? "No data").FontSize(10);

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return await Task.Run(() => document.GeneratePdf());
        }
    }
}

