using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ShopEase.Web.Areas.Admin.Models;
using ShopEase.Web.Data;
using ShopEase.Web.Models;

namespace ShopEase.Web.Areas.Admin.Controllers
{
    /// <summary>
    /// CRUD des produits du Back-Office.
    /// Même nom que le ProductsController du Front-Office, mais namespace et Area différents :
    /// /Products → Front (catalogue), /Admin/Products → Back-Office. Aucun conflit de route.
    /// Protégé par le rôle Admin grâce à la convention de l'Area.
    /// Réutilise le modèle Product et le ApplicationDbContext existants.
    /// </summary>
    [Area("Admin")]
    public class ProductsController : Controller
    {
        private const int PageSize = 10;

        private readonly ApplicationDbContext _context;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(ApplicationDbContext context, ILogger<ProductsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ===== LISTE =====

        // GET: /Admin/Products?search=...&categoryId=...&page=...
        public async Task<IActionResult> Index(string? search, int? categoryId, int page = 1)
        {
            var query = _context.Products.AsNoTracking().Include(p => p.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                // Recherche insensible à la casse quelle que soit la base
                // ("casque" trouve "Casque Bluetooth") : traduit en LOWER(...) LIKE en SQL.
                var term = search.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term));
            }
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId);
            }

            // Pagination côté serveur : on ne charge que les 10 produits de la page.
            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            var products = await query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            return View(new ProductListViewModel
            {
                Products = products,
                Search = search,
                CategoryId = categoryId,
                Categories = await GetCategoryOptionsAsync(categoryId),
                Page = page,
                PageSize = PageSize,
                TotalCount = totalCount
            });
        }

        // ===== DÉTAILS =====

        // GET: /Admin/Products/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var model = await GetDetailsAsync(id);
            return model == null ? NotFound() : View(model);
        }

        // ===== AJOUT =====

        // GET: /Admin/Products/Create
        public async Task<IActionResult> Create(int? categoryId)
        {
            var model = new ProductFormViewModel { CategoryId = categoryId };
            model.Categories = await GetCategoryOptionsAsync(categoryId);
            return View(model);
        }

        // POST: /Admin/Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            await ValidateAsync(model);
            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategoryOptionsAsync(model.CategoryId);
                return View(model);
            }

            var product = new Product();
            CopyToEntity(model, product);
            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Le produit « {product.Name} » a été ajouté.";
            return RedirectToAction(nameof(Index));
        }

        // ===== MODIFICATION =====

        // GET: /Admin/Products/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            var model = new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                ImageUrl = product.ImageUrl,
                CategoryId = product.CategoryId
            };
            model.Categories = await GetCategoryOptionsAsync(model.CategoryId);
            return View(model);
        }

        // POST: /Admin/Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([FromRoute] int id, ProductFormViewModel model)
        {
            // [FromRoute] : l'Id vient UNIQUEMENT de l'URL (un champ "Id" ajouté au
            // formulaire est ignoré et ne peut pas viser un autre produit).
            model.Id = id;

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }

            await ValidateAsync(model);
            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategoryOptionsAsync(model.CategoryId);
                return View(model);
            }

            // Seuls les champs du formulaire sont recopiés ; l'Id et les relations
            // avec les commandes ne sont jamais modifiés. Les commandes passées gardent
            // leur prix unitaire (OrderItem.UnitPrice) même si le prix change ici.
            CopyToEntity(model, product);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Le produit « {product.Name} » a été modifié.";
            return RedirectToAction(nameof(Index));
        }

        // ===== SUPPRESSION =====

        // GET: /Admin/Products/Delete/5 → page de confirmation
        public async Task<IActionResult> Delete(int id)
        {
            var model = await GetDetailsAsync(id);
            return model == null ? NotFound() : View(model);
        }

        // POST: /Admin/Products/Delete/5 → suppression réelle
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                TempData["Error"] = "Ce produit n'existe plus.";
                return RedirectToAction(nameof(Index));
            }

            // Vérification côté SERVEUR : un produit présent dans une commande ne peut pas
            // être supprimé (relation OrderItem → Product en Restrict dans la base, et
            // l'historique des commandes doit rester complet).
            var orderCount = await CountOrdersAsync(id);
            if (orderCount > 0)
            {
                TempData["Error"] =
                    $"Impossible de supprimer « {product.Name} » : il figure dans {orderCount} commande(s). " +
                    "Pour le retirer de la vente, mettez son stock à 0.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            try
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // Ex : une commande a été passée entre la vérification et la suppression.
                _logger.LogError(ex, "Échec de la suppression du produit {ProductId}.", id);
                TempData["Error"] = "La suppression a échoué : le produit est encore utilisé. Réessayez.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"Le produit « {product.Name} » a été supprimé.";
            return RedirectToAction(nameof(Index));
        }

        // ===== MÉTHODES PRIVÉES =====

        private async Task<ProductDetailsViewModel?> GetDetailsAsync(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            return product == null
                ? null
                : new ProductDetailsViewModel { Product = product, OrderCount = await CountOrdersAsync(id) };
        }

        /// <summary>Nombre de commandes distinctes contenant le produit.</summary>
        private Task<int> CountOrdersAsync(int productId) =>
            _context.OrderItems
                .Where(oi => oi.ProductId == productId)
                .Select(oi => oi.OrderId)
                .Distinct()
                .CountAsync();

        private async Task<IEnumerable<SelectListItem>> GetCategoryOptionsAsync(int? selectedId) =>
            await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name,
                    Selected = c.Id == selectedId
                })
                .ToListAsync();

        /// <summary>Nettoie les saisies et applique les règles que les attributs ne couvrent pas.</summary>
        private async Task ValidateAsync(ProductFormViewModel model)
        {
            model.Name = string.IsNullOrWhiteSpace(model.Name)
                ? string.Empty
                : Regex.Replace(model.Name.Trim(), @"\s+", " ");
            model.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            model.ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim();

            // Les valeurs nettoyées sont revalidées (ex : un nom fait uniquement d'espaces).
            ModelState.Remove(nameof(ProductFormViewModel.Name));
            ModelState.Remove(nameof(ProductFormViewModel.Description));
            ModelState.Remove(nameof(ProductFormViewModel.ImageUrl));
            TryValidateModel(model);

            // Relation Product → Category : la catégorie choisie doit exister en base
            // (un formulaire falsifié pourrait envoyer un identifiant inexistant).
            if (model.CategoryId.HasValue &&
                !await _context.Categories.AnyAsync(c => c.Id == model.CategoryId))
            {
                ModelState.AddModelError(nameof(ProductFormViewModel.CategoryId),
                    "La catégorie sélectionnée n'existe pas.");
            }

            if (model.ImageUrl != null && !IsAllowedImageUrl(model.ImageUrl))
            {
                ModelState.AddModelError(nameof(ProductFormViewModel.ImageUrl),
                    "L'URL doit commencer par http://, https:// ou / (image locale).");
            }
        }

        /// <summary>
        /// Même format que les URL déjà utilisées par le Front-Office (balise img src) :
        /// adresse web http(s) absolue, ou chemin local du site commençant par "/".
        /// Tout autre schéma (javascript:, data:, file:...) est refusé.
        /// </summary>
        private static bool IsAllowedImageUrl(string url)
        {
            if (url.StartsWith('/') && !url.StartsWith("//"))
            {
                return !url.Any(char.IsWhiteSpace);
            }
            return Uri.TryCreate(url, UriKind.Absolute, out var uri)
                   && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                   && !string.IsNullOrEmpty(uri.Host);
        }

        private static void CopyToEntity(ProductFormViewModel model, Product product)
        {
            product.Name = model.Name;
            product.Description = model.Description;
            product.Price = model.Price!.Value;
            product.Stock = model.Stock!.Value;
            product.ImageUrl = model.ImageUrl;
            product.CategoryId = model.CategoryId!.Value;
        }
    }
}
