using Microsoft.AspNetCore.Mvc;

namespace ShopEase.Web.Areas.Admin.Controllers
{
    /// <summary>
    /// Page d'accueil du Back-Office (/Admin).
    /// Pour l'instant une simple page de bienvenue : les statistiques réelles
    /// seront ajoutées dans la branche feature/admin-dashboard.
    /// Protégée automatiquement par la politique AdminOnly (convention de l'Area).
    /// </summary>
    [Area("Admin")]
    public class DashboardController : Controller
    {
        // GET: /Admin ou /Admin/Dashboard
        public IActionResult Index()
        {
            return View();
        }
    }
}
