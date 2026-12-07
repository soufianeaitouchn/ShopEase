namespace ShopEase.Web.Areas.Admin.Infrastructure
{
    /// <summary>
    /// Statuts de commande et transitions autorisées.
    ///
    /// Les valeurs sont EXACTEMENT celles déjà utilisées par le Front-Office :
    ///  - "En attente" : écrit par OrdersController.Checkout (et valeur par défaut d'Order.Status) ;
    ///  - les 5 valeurs reconnues par les badges de Views/Orders/Details.cshtml.
    /// Une seule source de vérité : le contrôleur et les vues admin passent par cette classe.
    /// </summary>
    public static class OrderStatuses
    {
        public const string Pending = "En attente";
        public const string Confirmed = "Confirmée";
        public const string Shipped = "Expédiée";
        public const string Delivered = "Livrée";
        public const string Cancelled = "Annulée";

        /// <summary>Ordre d'affichage (filtre, légende).</summary>
        public static readonly IReadOnlyList<string> All = new[] { Pending, Confirmed, Shipped, Delivered, Cancelled };

        // Cycle de vie : En attente → Confirmée → Expédiée → Livrée.
        // L'annulation est possible tant que le colis n'est pas parti.
        // Livrée et Annulée sont des statuts finaux.
        private static readonly IReadOnlyDictionary<string, string[]> Transitions = new Dictionary<string, string[]>
        {
            [Pending] = new[] { Confirmed, Cancelled },
            [Confirmed] = new[] { Shipped, Cancelled },
            [Shipped] = new[] { Delivered },
            [Delivered] = Array.Empty<string>(),
            [Cancelled] = Array.Empty<string>()
        };

        public static bool IsKnown(string? status) => status != null && Transitions.ContainsKey(status);

        /// <summary>Statuts vers lesquels on peut passer depuis le statut actuel (vide si final ou inconnu).</summary>
        public static IReadOnlyList<string> NextStatuses(string? current) =>
            current != null && Transitions.TryGetValue(current, out var next) ? next : Array.Empty<string>();

        public static bool CanTransition(string? from, string? to) =>
            to != null && NextStatuses(from).Contains(to);

        public static bool IsFinal(string? status) => IsKnown(status) && NextStatuses(status).Count == 0;

        /// <summary>Classes Bootstrap du badge (mêmes couleurs que le Front-Office).</summary>
        public static string BadgeClass(string? status) => status switch
        {
            Pending => "bg-warning text-dark",
            Confirmed => "bg-info text-dark",
            Shipped => "bg-primary",
            Delivered => "bg-success",
            Cancelled => "bg-danger",
            _ => "bg-secondary"
        };

        /// <summary>Couleur du statut dans les graphiques (mêmes teintes que les badges Bootstrap).</summary>
        public static string ChartColor(string? status) => status switch
        {
            Pending => "#ffc107",
            Confirmed => "#0dcaf0",
            Shipped => "#0d6efd",
            Delivered => "#198754",
            Cancelled => "#dc3545",
            _ => "#6c757d"
        };

        /// <summary>Libellé du bouton d'action vers un statut.</summary>
        public static string ActionLabel(string status) => status switch
        {
            Confirmed => "Confirmer la commande",
            Shipped => "Marquer comme expédiée",
            Delivered => "Marquer comme livrée",
            Cancelled => "Annuler la commande",
            _ => status
        };
    }
}
