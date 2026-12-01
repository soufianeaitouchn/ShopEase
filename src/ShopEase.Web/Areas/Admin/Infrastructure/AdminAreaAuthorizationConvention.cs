using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace ShopEase.Web.Areas.Admin.Infrastructure
{
    /// <summary>
    /// Convention MVC : tout contrôleur marqué [Area("Admin")] reçoit automatiquement
    /// la politique "AdminOnly". La sécurité est donc appliquée par défaut :
    /// un futur contrôleur du Back-Office est protégé même si on oublie [Authorize].
    /// Seules les actions marquées [AllowAnonymous] (ex : la page de connexion) y échappent.
    /// </summary>
    public class AdminAreaAuthorizationConvention : IControllerModelConvention
    {
        public void Apply(ControllerModel controller)
        {
            var area = controller.RouteValues.TryGetValue("area", out var value) ? value : null;

            if (string.Equals(area, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                controller.Filters.Add(new AuthorizeFilter(AdminRoles.AdminOnlyPolicy));
            }
        }
    }
}
