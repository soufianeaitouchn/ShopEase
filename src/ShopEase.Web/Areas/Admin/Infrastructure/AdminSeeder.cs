using Microsoft.AspNetCore.Identity;
using ShopEase.Web.Models;

namespace ShopEase.Web.Areas.Admin.Infrastructure
{
    /// <summary>
    /// Crée au démarrage :
    ///  - les rôles "Admin" et "Client" s'ils n'existent pas ;
    ///  - le compte administrateur initial, à partir de la configuration "AdminAccount".
    ///
    /// Aucun mot de passe n'est écrit dans le code ni dans appsettings.json :
    /// il est lu depuis les user-secrets ou une variable d'environnement
    /// (AdminAccount__Password). Sans configuration, aucun admin n'est créé.
    ///
    /// Le seeder est idempotent : relancer l'application ne crée pas de doublon
    /// et ne réinitialise jamais un mot de passe existant.
    /// </summary>
    public class AdminSeeder
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AdminSeeder> _logger;

        public AdminSeeder(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger<AdminSeeder> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            try
            {
                await EnsureRoleAsync(AdminRoles.Admin);
                await EnsureRoleAsync(AdminRoles.Client);
                await EnsureAdminAccountAsync();
            }
            catch (Exception ex)
            {
                // Ex : base pas encore créée (dotnet ef database update non lancé).
                // On ne bloque pas le démarrage du Front-Office pour autant.
                _logger.LogError(ex,
                    "Initialisation du Back-Office impossible (rôles / compte admin). " +
                    "Vérifiez que la base est à jour : dotnet ef database update.");
            }
        }

        private async Task EnsureRoleAsync(string roleName)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(roleName));
                _logger.LogInformation("Rôle {Role} créé.", roleName);
            }
        }

        private async Task EnsureAdminAccountAsync()
        {
            var section = _configuration.GetSection("AdminAccount");
            var email = section["Email"];
            var password = section["Password"];
            var fullName = section["FullName"];

            if (string.IsNullOrWhiteSpace(email))
            {
                _logger.LogWarning(
                    "Aucun compte administrateur configuré (AdminAccount:Email). " +
                    "Le Back-Office restera inaccessible tant qu'un admin n'existe pas.");
                return;
            }

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                if (string.IsNullOrWhiteSpace(password))
                {
                    _logger.LogWarning(
                        "AdminAccount:Password manquant : le compte {Email} n'a pas été créé.", email);
                    return;
                }

                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = string.IsNullOrWhiteSpace(fullName) ? "Administrateur" : fullName
                };

                var result = await _userManager.CreateAsync(user, password);
                if (!result.Succeeded)
                {
                    // On log les règles non respectées, jamais le mot de passe lui-même.
                    _logger.LogError("Création du compte admin {Email} échouée : {Errors}",
                        email, string.Join(" ", result.Errors.Select(e => e.Description)));
                    return;
                }

                _logger.LogInformation("Compte administrateur {Email} créé.", email);
            }

            if (!await _userManager.IsInRoleAsync(user, AdminRoles.Admin))
            {
                await _userManager.AddToRoleAsync(user, AdminRoles.Admin);
                _logger.LogInformation("Rôle Admin attribué à {Email}.", email);
            }
        }
    }
}
