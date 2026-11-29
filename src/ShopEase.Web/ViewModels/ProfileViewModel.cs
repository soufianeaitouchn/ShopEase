using System.ComponentModel.DataAnnotations;

namespace ShopEase.Web.ViewModels
{
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Le nom est obligatoire")]
        [Display(Name = "Nom complet")]
        public string FullName { get; set; } = string.Empty;

        // Affiché seulement (on ne le modifie pas ici)
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Adresse")]
        public string? Address { get; set; }

        [Display(Name = "Ville")]
        public string? City { get; set; }
    }
}