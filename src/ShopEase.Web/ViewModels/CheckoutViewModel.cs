using System.ComponentModel.DataAnnotations;

namespace ShopEase.Web.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "L'adresse de livraison est obligatoire")]
        [StringLength(200)]
        [Display(Name = "Adresse de livraison")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "La ville est obligatoire")]
        [StringLength(100)]
        [Display(Name = "Ville")]
        public string City { get; set; } = string.Empty;

        // Pour afficher le récapitulatif (rempli par le contrôleur)
        public List<CartItem> Items { get; set; } = new List<CartItem>();

        public decimal Total => Items.Sum(i => i.Total);
    }
}