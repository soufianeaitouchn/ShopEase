using System.ComponentModel.DataAnnotations;

namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>
    /// Données du formulaire d'ajout / de modification d'une catégorie.
    ///
    /// Pourquoi un ViewModel plutôt que le modèle Category directement ?
    ///  - Anti-overposting : seuls Id, Name et Description peuvent être envoyés par le
    ///    formulaire (impossible d'injecter la collection Products, par exemple).
    ///  - Messages de validation en français, sans modifier le modèle EF Category.
    /// Le contrôleur recopie ensuite ces valeurs dans l'entité Category existante.
    /// </summary>
    public class CategoryFormViewModel
    {
        /// <summary>0 lors d'un ajout, Id de la catégorie lors d'une modification.</summary>
        public int Id { get; set; }

        // Même limite (100) que le modèle Category, pour rester cohérent avec la base.
        [Required(ErrorMessage = "Le nom de la catégorie est obligatoire.")]
        [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser {1} caractères.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La description ne doit pas dépasser {1} caractères.")]
        [DataType(DataType.MultilineText)]
        [Display(Name = "Description")]
        public string? Description { get; set; }
    }
}
