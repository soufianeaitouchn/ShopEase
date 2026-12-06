using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Web.Areas.Admin.Infrastructure;
using ShopEase.Web.Areas.Admin.Models;
using ShopEase.Web.Data;

namespace ShopEase.Web.Areas.Admin.Controllers
{
    /// <summary>
    /// Gestion des commandes du Back-Office : consultation et changement de statut.
    /// Même nom que le OrdersController du Front-Office ("Mes commandes"), mais namespace
    /// et Area différents : /Orders → client, /Admin/Orders → administrateur.
    /// Protégé par le rôle Admin grâce à la convention de l'Area.
    ///
    /// Volontairement, il n'existe ni Create, ni Edit, ni Delete : une commande est créée
    /// par le client (checkout) et doit conserver son historique. Seul le statut évolue.
    /// </summary>
    [Area("Admin")]
    public class OrdersController : Controller
    {
        private const int PageSize = 10;

        private readonly ApplicationDbContext _context;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(ApplicationDbContext context, ILogger<OrdersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ===== LISTE =====

        // GET: /Admin/Orders?search=...&status=...&page=...
        public async Task<IActionResult> Index(string? search, string? status, int page = 1)
        {
            var query = _context.Orders.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                // "12" ou "#12" → numéro de commande ; sinon nom ou email du client.
                var term = search.Trim().TrimStart('#').Trim();
                var lowered = term.ToLower();
                if (int.TryParse(term, out var orderId))
                {
                    query = query.Where(o => o.Id == orderId
                        || (o.User != null && (o.User.FullName.ToLower().Contains(lowered)
                                               || (o.User.Email != null && o.User.Email.ToLower().Contains(lowered)))));
                }
                else
                {
                    query = query.Where(o => o.User != null
                        && (o.User.FullName.ToLower().Contains(lowered)
                            || (o.User.Email != null && o.User.Email.ToLower().Contains(lowered))));
                }
            }

            // Filtre par statut : seules les valeurs connues sont prises en compte.
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (OrderStatuses.IsKnown(status))
                {
                    query = query.Where(o => o.Status == status);
                }
                else
                {
                    status = null; // valeur inconnue dans l'URL : filtre ignoré
                }
            }

            var totalCount = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
            page = Math.Clamp(page, 1, totalPages);

            // Projection : on lit le client et le nombre d'articles sans charger les lignes.
            var orders = await query
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.Id)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .Select(o => new OrderListItemViewModel
                {
                    Id = o.Id,
                    OrderDate = o.OrderDate,
                    CustomerName = o.User != null ? o.User.FullName : "(client supprimé)",
                    CustomerEmail = o.User != null ? o.User.Email : null,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    ItemCount = o.Items.Sum(i => i.Quantity)
                })
                .ToListAsync();

            var countByStatus = await _context.Orders
                .AsNoTracking()
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            return View(new OrderListViewModel
            {
                Orders = orders,
                Search = search,
                Status = status,
                CountByStatus = countByStatus,
                Page = page,
                PageSize = PageSize,
                TotalCount = totalCount
            });
        }

        // ===== DÉTAILS =====

        // GET: /Admin/Orders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            // Chargement explicite des relations (client, lignes, produits) en une requête
            // pour éviter les références nulles dans la vue.
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .AsSplitQuery()
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(new OrderDetailsViewModel
            {
                Order = order,
                NextStatuses = OrderStatuses.NextStatuses(order.Status)
            });
        }

        // ===== CHANGEMENT DE STATUT =====

        // POST: /Admin/Orders/UpdateStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus([FromRoute] int id, OrderStatusUpdateViewModel model)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Choisissez un nouveau statut.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 1. Le statut demandé doit faire partie des statuts du projet.
            if (!OrderStatuses.IsKnown(model.NewStatus))
            {
                TempData["Error"] = $"Statut « {model.NewStatus} » invalide.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 2. La commande n'a pas changé depuis l'ouverture de la page.
            if (!string.Equals(order.Status, model.ExpectedStatus, StringComparison.Ordinal))
            {
                TempData["Error"] =
                    $"La commande a été modifiée entre-temps (statut actuel : « {order.Status} »). Vérifiez avant de recommencer.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 3. La transition doit être autorisée (ex : Livrée → En attente est refusé).
            if (!OrderStatuses.CanTransition(order.Status, model.NewStatus))
            {
                TempData["Error"] =
                    $"Impossible de passer de « {order.Status} » à « {model.NewStatus} ».";
                return RedirectToAction(nameof(Details), new { id });
            }

            var previousStatus = order.Status;

            // Seul le statut est modifié : montant, prix unitaires, quantités, adresse
            // et client restent intacts (informations financières non modifiables).
            order.Status = model.NewStatus;

            // Annulation : les quantités décrémentées au checkout sont remises en stock.
            // "Annulée" étant un statut final, cette remise ne peut avoir lieu qu'une fois.
            var restocked = 0;
            if (model.NewStatus == OrderStatuses.Cancelled)
            {
                foreach (var item in order.Items.Where(i => i.Product != null))
                {
                    item.Product!.Stock += item.Quantity;
                    restocked += item.Quantity;
                }
            }

            try
            {
                // Un seul SaveChanges : statut et stocks sont enregistrés ensemble (ou pas du tout).
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Échec du changement de statut de la commande {OrderId}.", id);
                TempData["Error"] = "Le statut n'a pas pu être enregistré. Réessayez.";
                return RedirectToAction(nameof(Details), new { id });
            }

            _logger.LogInformation("Commande {OrderId} : {From} → {To}.", id, previousStatus, model.NewStatus);

            TempData["Success"] = restocked > 0
                ? $"Commande #{id} annulée. {restocked} article(s) remis en stock."
                : $"Statut de la commande #{id} : « {previousStatus} » → « {model.NewStatus} ».";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
