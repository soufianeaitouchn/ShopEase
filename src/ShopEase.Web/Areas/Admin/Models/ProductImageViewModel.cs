namespace ShopEase.Web.Areas.Admin.Models
{
    /// <summary>
    /// Paramètres du partiel _ProductImage : vignette d'un produit avec image de remplacement.
    /// Size : "sm" (liste), "lg" (détails / suppression).
    /// </summary>
    public record ProductImageViewModel(string? Url, string Alt, string Size = "sm");
}
