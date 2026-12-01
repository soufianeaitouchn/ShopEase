namespace ShopEase.Web.ViewModels
{
    // Une ligne du panier (stockée dans la Session, pas dans la base)
    public class CartItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }

        // Calculé automatiquement : prix × quantité
        public decimal Total => UnitPrice * Quantity;
    }
}