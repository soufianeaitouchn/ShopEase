using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ShopEase.Web.Areas.Admin.Infrastructure
{
    /// <summary>
    /// Lit un nombre décimal en acceptant la virgule ET le point ("299,99" ou "299.99").
    ///
    /// Pourquoi ? ASP.NET Core lit les nombres des formulaires avec la culture du serveur.
    /// Sur un PC en français, "299.99" (envoyé par un champ HTML type="number") serait
    /// refusé, alors que "299,99" passerait. Ce binder rend la saisie indépendante de la
    /// culture, sans toucher à la configuration globale (Program.cs) ni au Front-Office.
    /// Utilisation : [ModelBinder(typeof(FlexibleDecimalModelBinder))] sur la propriété.
    /// </summary>
    public class FlexibleDecimalModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var name = bindingContext.ModelName;
            var result = bindingContext.ValueProvider.GetValue(name);
            if (result == ValueProviderResult.None)
            {
                return Task.CompletedTask; // champ absent : [Required] s'en chargera
            }

            bindingContext.ModelState.SetModelValue(name, result);
            var raw = result.FirstValue;

            if (string.IsNullOrWhiteSpace(raw))
            {
                bindingContext.Result = ModelBindingResult.Success(null); // vide : [Required]
                return Task.CompletedTask;
            }

            // Supprime les espaces (séparateurs de milliers "1 299,99") et uniformise la virgule.
            var normalized = new string(raw.Where(c => !char.IsWhiteSpace(c)).ToArray()).Replace(',', '.');

            if (decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out var value))
            {
                bindingContext.Result = ModelBindingResult.Success(value);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(name, "Le prix doit être un nombre valide (ex : 149,50).");
                bindingContext.Result = ModelBindingResult.Failed();
            }
            return Task.CompletedTask;
        }
    }
}
