using ShopEase.Web.Models;

namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>Produit + nombre de lignes de commande qui le référencent (Details et Delete).</summary>
    public class ProductDetailsViewModel
    {
        public Product Product { get; set; } = null!;

        /// <summary>Nombre de commandes contenant ce produit.</summary>
        public int OrderCount { get; set; }

        public bool CanDelete => OrderCount == 0;
    }
}
