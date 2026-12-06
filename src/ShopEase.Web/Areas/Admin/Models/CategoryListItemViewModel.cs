namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>
    /// Ligne du tableau de la liste des catégories.
    /// On projette directement le nombre de produits (COUNT SQL) au lieu de charger
    /// tous les produits de chaque catégorie : la requête reste légère.
    /// </summary>
    public class CategoryListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int ProductCount { get; set; }
    }
}
