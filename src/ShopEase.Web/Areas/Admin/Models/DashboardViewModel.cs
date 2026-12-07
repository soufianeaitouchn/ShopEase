namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>
    /// Toutes les données affichées par le tableau de bord.
    /// Calculées par DashboardService (lecture seule), affichées par Views/Dashboard/Index.cshtml.
    /// </summary>
    public class DashboardViewModel
    {
        // ===== Cartes =====
        public int ProductCount { get; set; }
        public int CategoryCount { get; set; }

        /// <summary>Utilisateurs ayant le rôle "Client" (les administrateurs ne sont pas comptés).</summary>
        public int ClientCount { get; set; }

        public int OrderCount { get; set; }
        public int PendingOrderCount { get; set; }
        public int DeliveredOrderCount { get; set; }

        /// <summary>Chiffre d'affaires réalisé = somme des commandes « Livrée ».</summary>
        public decimal Revenue { get; set; }

        /// <summary>Indicateur secondaire, NON inclus dans le CA : commandes « Confirmée » + « Expédiée ».</summary>
        public decimal InProgressAmount { get; set; }
        public int InProgressOrderCount { get; set; }

        // ===== Graphiques et tableaux =====
        public IReadOnlyList<MonthlySalesPoint> MonthlySales { get; set; } = Array.Empty<MonthlySalesPoint>();
        public IReadOnlyList<StatusCount> OrdersByStatus { get; set; } = Array.Empty<StatusCount>();
        public IReadOnlyList<RecentOrderItem> RecentOrders { get; set; } = Array.Empty<RecentOrderItem>();
        public IReadOnlyList<TopProductItem> TopProducts { get; set; } = Array.Empty<TopProductItem>();

        public bool HasOrders => OrderCount > 0;
        public bool HasSales => MonthlySales.Any(m => m.OrderCount > 0);
        public decimal MonthlySalesTotal => MonthlySales.Sum(m => m.Revenue);
    }

    /// <summary>Ventes (commandes livrées) d'un mois.</summary>
    public class MonthlySalesPoint
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string Label { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
    }

    public class StatusCount
    {
        public string Status { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    /// <summary>Ligne « Dernières commandes » : seulement le nom du client (pas d'email ni d'adresse).</summary>
    public class RecentOrderItem
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>Produit le plus vendu : quantités et montant réellement commandés (hors annulations).</summary>
    public class TopProductItem
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }
}
