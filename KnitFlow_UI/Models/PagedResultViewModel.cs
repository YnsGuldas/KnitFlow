namespace KnitFlow_UI.Models
{
    // API'den gelen sayfalı listeler (Loglar, Siparişler, Sapma Raporları) için ortak model
    public class PagedResultViewModel<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 7;

        public int TotalPages
        {
            get
            {
                if (PageSize <= 0 || TotalCount <= 0)
                {
                    return 1;
                }

                return (int)Math.Ceiling((double)TotalCount / PageSize);
            }
        }
    }
}
