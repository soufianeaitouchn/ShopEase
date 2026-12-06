using Microsoft.AspNetCore.Mvc.Rendering;
using ShopEase.Web.Models;

namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>Une page de la liste des produits, avec les filtres et la pagination.</summary>
    public class ProductListViewModel
    {
        public IReadOnlyList<Product> Products { get; set; } = new List<Product>();

        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();

        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool HasFilter => !string.IsNullOrWhiteSpace(Search) || CategoryId.HasValue;
    }
}
