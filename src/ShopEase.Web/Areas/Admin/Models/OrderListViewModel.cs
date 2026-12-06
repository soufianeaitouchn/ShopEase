namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>Une ligne de la liste des commandes (projection SQL, sans charger les lignes).</summary>
    public class OrderListItemViewModel
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerEmail { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int ItemCount { get; set; }
    }

    /// <summary>Une page de la liste des commandes, avec recherche, filtre et pagination.</summary>
    public class OrderListViewModel
    {
        public IReadOnlyList<OrderListItemViewModel> Orders { get; set; } = new List<OrderListItemViewModel>();
        public string? Search { get; set; }
        public string? Status { get; set; }

        /// <summary>Nombre de commandes par statut (toutes commandes confondues).</summary>
        public IReadOnlyDictionary<string, int> CountByStatus { get; set; } = new Dictionary<string, int>();

        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        public bool HasFilter => !string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(Status);
    }
}
