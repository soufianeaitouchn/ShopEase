using Microsoft.AspNetCore.Mvc;
using ShopEase.Web.Data;
using ShopEase.Web.Helpers;
using ShopEase.Web.ViewModels;

namespace ShopEase.Web.Controllers
{
    public class CartController : Controller
    {
        private const string CartKey = "Cart";
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Lire le panier depuis la Session (liste vide s'il n'existe pas)
        private List<CartItem> GetCart()
        {
            return HttpContext.Session.GetObject<List<CartItem>>(CartKey) ?? new List<CartItem>();
        }

        // Enregistrer le panier dans la Session
        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetObject(CartKey, cart);
        }

        // GET: /Cart
        public IActionResult Index()
        {
            return View(GetCart());
        }

        // POST: /Cart/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            if (quantity < 1) quantity = 1;

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            int newQuantity = (item?.Quantity ?? 0) + quantity;

            // Vérifier le stock
            if (newQuantity > product.Stock)
            {
                TempData["Error"] = $"Stock insuffisant : il reste {product.Stock} « {product.Name} ».";
                return RedirectToAction("Details", "Products", new { id = productId });
            }

            if (item == null)
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    UnitPrice = product.Price,
                    Quantity = quantity
                });
            }
            else
            {
                item.Quantity = newQuantity;
            }

            SaveCart(cart);
            TempData["Success"] = $"« {product.Name} » a été ajouté au panier.";
            return RedirectToAction("Index");
        }

        // POST: /Cart/Update
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            if (item == null)
            {
                return RedirectToAction("Index");
            }

            var product = await _context.Products.FindAsync(productId);
            if (product != null && quantity > product.Stock)
            {
                TempData["Error"] = $"Stock insuffisant : maximum {product.Stock} pour « {product.Name} ».";
                quantity = product.Stock;
            }

            if (quantity <= 0)
            {
                cart.Remove(item);
            }
            else
            {
                item.Quantity = quantity;
            }

            SaveCart(cart);
            return RedirectToAction("Index");
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.ProductId == productId);
            SaveCart(cart);
            return RedirectToAction("Index");
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(CartKey);
            return RedirectToAction("Index");
        }
    }
}