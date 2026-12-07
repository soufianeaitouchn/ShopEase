using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Web.Areas.Admin.Services;

namespace ShopEase.Web.Areas.Admin.Infrastructure
{
    /// <summary>
    /// Point d'entrée unique du Back-Office dans Program.cs.
    /// Tout le paramétrage admin vit ici (dans Areas/Admin) pour que Program.cs,
    /// partagé avec le Front-Office, ne reçoive que deux lignes.
    /// </summary>
    public static class AdminAreaExtensions
    {
        private const string AdminLoginPath = "/Admin/Account/Login";
        private const string AdminAccessDeniedPath = "/Admin/Account/AccessDenied";

        /// <summary>
        /// À appeler APRÈS AddIdentity : Identity remplace l'objet Events du cookie,
        /// nos réglages doivent donc passer après les siens.
        /// </summary>
        public static IServiceCollection AddAdminArea(this IServiceCollection services)
        {
            // 1. Politique "AdminOnly" = utilisateur connecté ET dans le rôle Admin.
            services.AddAuthorization(options =>
            {
                options.AddPolicy(AdminRoles.AdminOnlyPolicy, policy =>
                    policy.RequireAuthenticatedUser().RequireRole(AdminRoles.Admin));
            });

            // 2. Toute l'Area Admin est protégée par cette politique.
            services.Configure<MvcOptions>(options =>
                options.Conventions.Add(new AdminAreaAuthorizationConvention()));

            // 3. Redirections propres au Back-Office.
            //    Le cookie d'Identity est partagé avec le Front-Office : on ne change PAS
            //    ses chemins par défaut (/Account/Login). On intercepte seulement les
            //    redirections déclenchées par une URL /Admin/...
            services.ConfigureApplicationCookie(options =>
            {
                var defaultRedirectToLogin = options.Events.OnRedirectToLogin;
                var defaultRedirectToAccessDenied = options.Events.OnRedirectToAccessDenied;

                options.Events.OnRedirectToLogin = context =>
                    IsAdminRequest(context.Request)
                        ? RedirectTo(context, AdminLoginPath, withReturnUrl: true)
                        : defaultRedirectToLogin(context);

                options.Events.OnRedirectToAccessDenied = context =>
                    IsAdminRequest(context.Request)
                        ? RedirectTo(context, AdminAccessDeniedPath, withReturnUrl: false)
                        : defaultRedirectToAccessDenied(context);
            });

            // 4. Calcul des statistiques du tableau de bord (un par requête HTTP, comme le DbContext).
            services.AddScoped<DashboardService>();

            return services;
        }

        /// <summary>Crée les rôles et le compte administrateur initial au démarrage.</summary>
        public static async Task SeedAdminAreaAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var seeder = ActivatorUtilities.CreateInstance<AdminSeeder>(scope.ServiceProvider);
            await seeder.SeedAsync();
        }

        private static bool IsAdminRequest(HttpRequest request) =>
            request.Path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase);

        private static Task RedirectTo(
            Microsoft.AspNetCore.Authentication.RedirectContext<CookieAuthenticationOptions> context,
            string path,
            bool withReturnUrl)
        {
            var request = context.Request;
            var target = request.PathBase + path;

            if (withReturnUrl)
            {
                var returnUrl = request.PathBase + request.Path + request.QueryString;
                target += "?ReturnUrl=" + Uri.EscapeDataString(returnUrl);
            }

            // Requêtes AJAX/API : on renvoie un code HTTP plutôt qu'une page HTML.
            if (IsAjaxRequest(request))
            {
                context.Response.StatusCode = withReturnUrl
                    ? StatusCodes.Status401Unauthorized
                    : StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(target);
            return Task.CompletedTask;
        }

        private static bool IsAjaxRequest(HttpRequest request) =>
            string.Equals(request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.Ordinal);
    }
}
