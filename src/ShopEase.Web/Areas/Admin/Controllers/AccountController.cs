using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ShopEase.Web.Areas.Admin.Infrastructure;
using ShopEase.Web.Models;
using ShopEase.Web.ViewModels;

namespace ShopEase.Web.Areas.Admin.Controllers
{
    /// <summary>
    /// Connexion / déconnexion du Back-Office.
    /// Utilise le même système Identity (même cookie, mêmes utilisateurs) que le
    /// Front-Office, mais n'accepte que les comptes ayant le rôle Admin.
    /// Le LoginViewModel du Front-Office est réutilisé (pas de doublon).
    /// </summary>
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AccountController> _logger;

        // Message volontairement vague : on ne révèle pas si l'email existe
        // ni si le compte est un compte client.
        private const string InvalidLoginMessage = "Identifiants invalides ou accès non autorisé.";

        public AccountController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ILogger<AccountController> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: /Admin/Account/Login
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // Un admin déjà connecté n'a pas besoin de revoir le formulaire.
            if (User.IsInRole(AdminRoles.Admin))
            {
                return RedirectToLocal(returnUrl);
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // POST: /Admin/Account/Login
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            // 1. Le compte doit exister ET être administrateur.
            //    Un client ne peut donc jamais ouvrir de session via cette page.
            if (user == null || !await _userManager.IsInRoleAsync(user, AdminRoles.Admin))
            {
                _logger.LogWarning("Tentative de connexion admin refusée pour {Email}.", model.Email);
                ModelState.AddModelError(string.Empty, InvalidLoginMessage);
                return View(model);
            }

            // 2. Vérification du mot de passe. lockoutOnFailure: true => après
            //    5 échecs (réglage par défaut d'Identity) le compte est bloqué 5 minutes.
            var result = await _signInManager.PasswordSignInAsync(
                user, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                _logger.LogInformation("Administrateur {Email} connecté.", model.Email);
                return RedirectToLocal(returnUrl);
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty,
                    "Trop de tentatives échouées. Compte temporairement bloqué, réessayez dans quelques minutes.");
                return View(model);
            }

            ModelState.AddModelError(string.Empty, InvalidLoginMessage);
            return View(model);
        }

        // POST: /Admin/Account/Logout
        // Protégé par la politique AdminOnly (convention de l'Area).
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData["Success"] = "Vous avez été déconnecté.";
            return RedirectToAction(nameof(Login));
        }

        // GET: /Admin/Account/AccessDenied
        // Affichée quand un utilisateur connecté SANS le rôle Admin (ex : un client)
        // tente d'ouvrir une page du Back-Office.
        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        /// <summary>Évite les redirections ouvertes : seules les URL locales sont suivies.</summary>
        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }
    }
}
