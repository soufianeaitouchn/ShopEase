namespace ShopEase.Web.Areas.Admin.Infrastructure
{
    /// <summary>
    /// Noms des rôles et de la politique d'autorisation utilisés par l'application.
    /// Centraliser ces chaînes évite les fautes de frappe ("admin" vs "Admin").
    /// "Client" est la valeur déjà utilisée par le Front-Office (AccountController.Register).
    /// </summary>
    public static class AdminRoles
    {
        public const string Admin = "Admin";
        public const string Client = "Client";

        /// <summary>Politique appliquée à tout le Back-Office : rôle Admin obligatoire.</summary>
        public const string AdminOnlyPolicy = "AdminOnly";
    }
}
