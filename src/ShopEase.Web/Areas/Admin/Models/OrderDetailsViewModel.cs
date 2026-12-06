using ShopEase.Web.Models;

namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>Commande complète (client + lignes + produits) et statuts suivants possibles.</summary>
    public class OrderDetailsViewModel
    {
        public Order Order { get; set; } = null!;
        public IReadOnlyList<string> NextStatuses { get; set; } = Array.Empty<string>();

        /// <summary>Somme des lignes (quantité × prix unitaire figé), pour contrôle d'intégrité.</summary>
        public decimal ItemsTotal => Order.Items.Sum(i => i.UnitPrice * i.Quantity);
        public bool TotalMatches => ItemsTotal == Order.TotalAmount;
    }
}
