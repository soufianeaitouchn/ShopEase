using System.ComponentModel.DataAnnotations;

namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>
    /// Seules données acceptées par UpdateStatus (anti-overposting) :
    /// impossible d'envoyer un montant, une adresse ou un client.
    /// </summary>
    public class OrderStatusUpdateViewModel
    {
        [Required(ErrorMessage = "Choisissez un nouveau statut.")]
        public string NewStatus { get; set; } = string.Empty;

        /// <summary>
        /// Statut affiché à l'admin au moment où il a ouvert la page. Si la commande a changé
        /// entre-temps (autre admin, autre onglet), la modification est refusée.
        /// </summary>
        [Required]
        public string ExpectedStatus { get; set; } = string.Empty;
    }
}
