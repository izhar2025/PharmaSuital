namespace PharmaSuital.Models.ViewModels
{
    // Generic paged result wrapper used by list Index actions so large tables (products,
    // clients, sales, transfers) don't load their entire contents on every request.
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalCount { get; set; }

        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }

    // Minimal model for the shared Views/Shared/_Pager.cshtml partial.
    public class PagerModel
    {
        public int PageNumber { get; }
        public int TotalPages { get; }

        public PagerModel(int pageNumber, int totalPages)
        {
            PageNumber = pageNumber;
            TotalPages = totalPages;
        }
    }
}
