using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Web.Data;
using ShopEase.Web.Helpers;
using ShopEase.Web.Models;
using ShopEase.Web.ViewModels;

namespace ShopEase.Web.Controllers
{
    [Authorize] // Il faut être connecté pour commander
    public class OrdersController : Controller
    {
        private const string CartKey = "Cart";
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrdersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private List<CartItem> GetCart()
        {
            return HttpContext.Session.GetObject<List<CartItem>>(CartKey) ?? new List<CartItem>();
        }

        // ===== VALIDATION =====

        // GET: /Orders/Checkout
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["Error"] = "Votre panier est vide.";
                return RedirectToAction("Index", "Cart");
            }

            // Préremplir l'adresse depuis le profil
            var user = await _userManager.GetUserAsync(User);
            var model = new CheckoutViewModel
            {
                Address = user?.Address ?? string.Empty,
                City = user?.City ?? string.Empty,
                Items = cart
            };
            return View(model);
        }

        // POST: /Orders/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["Error"] = "Votre panier est vide.";
                return RedirectToAction("Index", "Cart");
            }

            model.Items = cart; // le récapitulatif vient TOUJOURS de la Session

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1. Charger les vrais produits depuis la base
            var productIds = cart.Select(c => c.ProductId).ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            // 2. Vérifier le stock de chaque article
            foreach (var item in cart)
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product == null || product.Stock < item.Quantity)
                {
                    ModelState.AddModelError(string.Empty,
                        $"Stock insuffisant pour « {item.ProductName} » (disponible : {product?.Stock ?? 0}).");
                }
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 3. Créer la commande
            var order = new Order
            {
                UserId = _userManager.GetUserId(User)!,
                OrderDate = DateTime.Now,
                Status = "En attente",
                ShippingAddress = $"{model.Address}, {model.City}"
            };

            // 4. Créer les lignes + diminuer le stock
            foreach (var item in cart)
            {
                var product = products.First(p => p.Id == item.ProductId);

                order.Items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price // prix actuel de la base
                });

                product.Stock -= item.Quantity;
            }

            order.TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);

            // 5. Tout enregistrer en une seule fois
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // 6. Vider le panier
            HttpContext.Session.Remove(CartKey);

            return RedirectToAction("Confirmation", new { id = order.Id });
        }

        // ===== CONFIRMATION =====

        // GET: /Orders/Confirmation/12
        public async Task<IActionResult> Confirmation(int id)
        {
            var userId = _userManager.GetUserId(User);
            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }
            return View(order);
        }

        // ===== MES COMMANDES =====

        // GET: /Orders
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .Include(o => o.Items)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: /Orders/Details/12
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);
            var order = await _context.Orders
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }
            return View(order);
        }
    }
}