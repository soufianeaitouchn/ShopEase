using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using ShopEase.Web.Areas.Admin.Infrastructure;

namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>
    /// Données du formulaire d'ajout / de modification d'un produit.
    /// Anti-overposting : seuls ces champs peuvent être envoyés ; le contrôleur les recopie
    /// dans l'entité Product existante (le modèle EF n'est pas modifié).
    /// Les types nullables (decimal?, int?) permettent à [Required] de détecter un champ vide.
    /// </summary>
    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du produit est obligatoire.")]
        [StringLength(150, ErrorMessage = "Le nom ne doit pas dépasser {1} caractères.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "La description ne doit pas dépasser {1} caractères.")]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Le prix est obligatoire.")]
        [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Le prix doit être compris entre 0,01 et 1 000 000 DH.")]
        [ModelBinder(typeof(FlexibleDecimalModelBinder))]
        [Display(Name = "Prix (DH)")]
        public decimal? Price { get; set; }

        [Required(ErrorMessage = "Le stock est obligatoire.")]
        [Range(0, 100000, ErrorMessage = "Le stock doit être compris entre {1} et {2}.")]
        [Display(Name = "Stock")]
        public int? Stock { get; set; }

        // Obligatoire dans le Back-Office : le Front-Office n'affiche pas d'image de
        // remplacement, un produit sans URL y apparaîtrait avec une image cassée.
        // Le format (http/https ou chemin local "/") est vérifié par le contrôleur.
        [Required(ErrorMessage = "L'URL de l'image est obligatoire.")]
        [StringLength(500, ErrorMessage = "L'URL ne doit pas dépasser {1} caractères.")]
        [Display(Name = "URL de l'image")]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "Choisissez une catégorie.")]
        [Display(Name = "Catégorie")]
        public int? CategoryId { get; set; }

        /// <summary>Liste déroulante des catégories (remplie par le contrôleur, jamais lue du formulaire).</summary>
        [BindNever]
        [ValidateNever]
        public IEnumerable<SelectListItem> Categories { get; set; } = Enumerable.Empty<SelectListItem>();
    }
}
