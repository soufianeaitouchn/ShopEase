using Microsoft.AspNetCore.Mvc;
using ShopEase.Web.Areas.Admin.Services;

namespace ShopEase.Web.Areas.Admin.Controllers
{
    /// <summary>
    /// Page d'accueil du Back-Office (/Admin) : statistiques de la boutique.
    /// Le contrôleur ne fait qu'afficher : tous les calculs sont dans DashboardService.
    /// Lecture seule (aucune action POST). Protégé par la politique AdminOnly
    /// (convention de l'Area) : anonyme → connexion admin, client → accès refusé.
    /// </summary>
    [Area("Admin")]
    public class DashboardController : Controller
    {
        private readonly DashboardService _dashboard;

        public DashboardController(DashboardService dashboard)
        {
            _dashboard = dashboard;
        }

        // GET: /Admin ou /Admin/Dashboard
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _dashboard.GetDashboardAsync();
            return View(model);
        }
    }
}
