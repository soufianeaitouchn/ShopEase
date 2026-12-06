using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Web.Areas.Admin.Models;
using ShopEase.Web.Data;
using ShopEase.Web.Models;

namespace ShopEase.Web.Areas.Admin.Controllers
{
    /// <summary>
    /// CRUD des catégories du Back-Office.
    /// Protégé par le rôle Admin grâce à la convention de l'Area
    /// (voir Infrastructure/AdminAreaAuthorizationConvention.cs) : aucune action
    /// n'est accessible à un visiteur anonyme ou à un client.
    /// Réutilise le modèle Category et le ApplicationDbContext existants.
    /// </summary>
    [Area("Admin")]
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(ApplicationDbContext context, ILogger<CategoriesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ===== LISTE =====

        // GET: /Admin/Categories?search=...
        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Categories.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(c => c.Name.Contains(term));
            }

            // Projection : le nombre de produits est calculé par SQL (COUNT),
            // sans charger les produits eux-mêmes.
            var categories = await query
                .OrderBy(c => c.Name)
                .Select(c => new CategoryListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    ProductCount = c.Products.Count()
                })
                .ToListAsync();

            ViewBag.Search = search;
            return View(categories);
        }

        // ===== DÉTAILS =====

        // GET: /Admin/Categories/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var category = await FindWithProductsAsync(id);
            if (category == null)
            {
                return NotFound();
            }
            return View(category);
        }

        // ===== AJOUT =====

        // GET: /Admin/Categories/Create
        public IActionResult Create()
        {
            return View(new CategoryFormViewModel());
        }

        // POST: /Admin/Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            await ValidateAsync(model, currentId: null);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var category = new Category
            {
                Name = model.Name,
                Description = model.Description
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"La catégorie « {category.Name} » a été ajoutée.";
            return RedirectToAction(nameof(Index));
        }

        // ===== MODIFICATION =====

        // GET: /Admin/Categories/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            if (category == null)
            {
                return NotFound();
            }

            return View(new CategoryFormViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description
            });
        }

        // POST: /Admin/Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, CategoryFormViewModel model)
        {
            // [FromRoute] : l'Id vient UNIQUEMENT de l'URL. Sans cet attribut, ASP.NET Core
            // lirait d'abord un champ "Id" du formulaire (les valeurs du formulaire sont
            // prioritaires), et un formulaire falsifié pourrait modifier une autre catégorie.
            model.Id = id;

            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            await ValidateAsync(model, currentId: id);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Seuls Name et Description sont modifiables (anti-overposting).
            category.Name = model.Name;
            category.Description = model.Description;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"La catégorie « {category.Name} » a été modifiée.";
            return RedirectToAction(nameof(Index));
        }

        // ===== SUPPRESSION =====

        // GET: /Admin/Categories/Delete/5 → page de confirmation
        public async Task<IActionResult> Delete(int id)
        {
            var category = await FindWithProductsAsync(id);
            if (category == null)
            {
                return NotFound();
            }
            return View(category);
        }

        // POST: /Admin/Categories/Delete/5 → suppression réelle
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Cette catégorie n'existe plus.";
                return RedirectToAction(nameof(Index));
            }

            // Vérification côté SERVEUR, indépendante de l'interface :
            // la relation Category → Products est en suppression en cascade dans la base,
            // supprimer une catégorie non vide effacerait donc tous ses produits.
            var productCount = await _context.Products.CountAsync(p => p.CategoryId == id);
            if (productCount > 0)
            {
                TempData["Error"] =
                    $"Impossible de supprimer « {category.Name} » : {productCount} produit(s) y sont rattaché(s). " +
                    "Déplacez ou supprimez d'abord ces produits.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            try
            {
                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // Ex : un produit a été ajouté entre la vérification et la suppression.
                _logger.LogError(ex, "Échec de la suppression de la catégorie {CategoryId}.", id);
                TempData["Error"] = "La suppression a échoué : la catégorie est encore utilisée. Réessayez.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"La catégorie « {category.Name} » a été supprimée.";
            return RedirectToAction(nameof(Index));
        }

        // ===== MÉTHODES PRIVÉES =====

        private Task<Category?> FindWithProductsAsync(int id) =>
            _context.Categories
                .AsNoTracking()
                .Include(c => c.Products.OrderBy(p => p.Name))
                .FirstOrDefaultAsync(c => c.Id == id);

        /// <summary>
        /// Nettoie les saisies puis vérifie l'unicité du nom.
        /// "  maison  " ou "MAISON" sont considérés comme le même nom que "Maison".
        /// </summary>
        private async Task ValidateAsync(CategoryFormViewModel model, int? currentId)
        {
            model.Name = Normalize(model.Name);
            model.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

            // Les valeurs nettoyées doivent être celles réaffichées en cas d'erreur.
            ModelState.Remove(nameof(CategoryFormViewModel.Name));
            ModelState.Remove(nameof(CategoryFormViewModel.Description));
            TryValidateModel(model);

            if (string.IsNullOrEmpty(model.Name))
            {
                return; // déjà signalé par [Required]
            }

            // Comparaison faite en C# (et non en SQL) pour ne pas dépendre de la
            // collation de la base : insensible aux majuscules et aux espaces.
            var existingNames = await _context.Categories
                .AsNoTracking()
                .Where(c => currentId == null || c.Id != currentId)
                .Select(c => c.Name)
                .ToListAsync();

            if (existingNames.Any(n => string.Equals(Normalize(n), model.Name, StringComparison.InvariantCultureIgnoreCase)))
            {
                ModelState.AddModelError(nameof(CategoryFormViewModel.Name),
                    "Une catégorie portant ce nom existe déjà.");
            }
        }

        /// <summary>Supprime les espaces au début/à la fin et réduit les espaces multiples.</summary>
        private static string Normalize(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : Regex.Replace(value.Trim(), @"\s+", " ");
    }
}
