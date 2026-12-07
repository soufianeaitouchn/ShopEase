using System.Globalization;
using Microsoft.EntityFrameworkCore;
using ShopEase.Web.Areas.Admin.Infrastructure;
using ShopEase.Web.Areas.Admin.Models;
using ShopEase.Web.Data;

namespace ShopEase.Web.Areas.Admin.Services
{
    /// <summary>
    /// Calcul des statistiques du tableau de bord (lecture seule).
    ///
    /// Principes :
    ///  - AsNoTracking : aucune entité n'est suivie, rien ne peut être modifié ;
    ///  - les COUNT / SUM / GROUP BY sont exécutés par SQL Server : aucune liste complète
    ///    de commandes ou de produits n'est chargée en mémoire ;
    ///  - requêtes exécutées l'une après l'autre (un DbContext ne supporte pas les
    ///    requêtes parallèles) : 7 requêtes au total, quel que soit le volume de données.
    ///
    /// Règle du chiffre d'affaires (validée) : seules les commandes « Livrée » comptent.
    /// « Confirmée » + « Expédiée » forment un indicateur séparé (« en cours »).
    /// </summary>
    public class DashboardService
    {
        public const int SalesMonths = 12;
        public const int RecentOrdersCount = 10;
        public const int TopProductsCount = 5;

        private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

        private readonly ApplicationDbContext _context;

        public DashboardService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardViewModel> GetDashboardAsync()
        {
            var model = new DashboardViewModel
            {
                ProductCount = await _context.Products.AsNoTracking().CountAsync(),
                CategoryCount = await _context.Categories.AsNoTracking().CountAsync(),
                ClientCount = await CountClientsAsync()
            };

            // 1 seule requête GROUP BY Status → nombre ET montant par statut.
            // On en déduit : total, en attente, livrées, CA et montant « en cours ».
            var byStatus = await _context.Orders
                .AsNoTracking()
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count(), Amount = g.Sum(o => o.TotalAmount) })
                .ToListAsync();

            int CountOf(string s) => byStatus.Where(x => x.Status == s).Sum(x => x.Count);
            decimal AmountOf(string s) => byStatus.Where(x => x.Status == s).Sum(x => x.Amount);

            model.OrderCount = byStatus.Sum(x => x.Count);
            model.PendingOrderCount = CountOf(OrderStatuses.Pending);
            model.DeliveredOrderCount = CountOf(OrderStatuses.Delivered);
            model.Revenue = AmountOf(OrderStatuses.Delivered);
            model.InProgressAmount = AmountOf(OrderStatuses.Confirmed) + AmountOf(OrderStatuses.Shipped);
            model.InProgressOrderCount = CountOf(OrderStatuses.Confirmed) + CountOf(OrderStatuses.Shipped);

            // Les 5 statuts du projet, dans l'ordre du cycle de vie (0 si aucune commande).
            // Un statut inconnu en base (ne devrait pas exister) est ajouté à la fin pour
            // que la somme du graphique reste égale au nombre total de commandes.
            model.OrdersByStatus = OrderStatuses.All
                .Select(s => new StatusCount { Status = s, Count = CountOf(s) })
                .Concat(byStatus
                    .Where(x => !OrderStatuses.IsKnown(x.Status))
                    .Select(x => new StatusCount { Status = x.Status, Count = x.Count }))
                .ToList();

            model.MonthlySales = await GetMonthlySalesAsync(DateTime.Now);
            model.RecentOrders = await GetRecentOrdersAsync();
            model.TopProducts = await GetTopProductsAsync();

            return model;
        }

        /// <summary>
        /// Clients = utilisateurs du rôle "Client". Jointure UserRoles/Roles traduite en
        /// un seul COUNT SQL (UserManager.GetUsersInRoleAsync chargerait tous les comptes).
        /// </summary>
        private Task<int> CountClientsAsync() =>
            _context.UserRoles
                .AsNoTracking()
                .Join(_context.Roles.Where(r => r.Name == AdminRoles.Client),
                      ur => ur.RoleId, r => r.Id, (ur, r) => ur.UserId)
                .Distinct()
                .CountAsync();

        /// <summary>
        /// CA mensuel des commandes livrées sur les 12 derniers mois (mois en cours inclus).
        /// Le modèle n'a pas de date de livraison : la vente est rattachée au mois de la
        /// commande (OrderDate). Les mois sans vente sont complétés à 0 en C#.
        /// </summary>
        private async Task<IReadOnlyList<MonthlySalesPoint>> GetMonthlySalesAsync(DateTime now)
        {
            var firstMonth = new DateTime(now.Year, now.Month, 1).AddMonths(-(SalesMonths - 1));

            var rows = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Status == OrderStatuses.Delivered && o.OrderDate >= firstMonth)
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new
                {
                    g.Key.Year,
                    g.Key.Month,
                    Revenue = g.Sum(o => o.TotalAmount),
                    Count = g.Count()
                })
                .ToListAsync();

            return Enumerable.Range(0, SalesMonths)
                .Select(i => firstMonth.AddMonths(i))
                .Select(m =>
                {
                    var row = rows.FirstOrDefault(r => r.Year == m.Year && r.Month == m.Month);
                    return new MonthlySalesPoint
                    {
                        Year = m.Year,
                        Month = m.Month,
                        Label = French.TextInfo.ToTitleCase(m.ToString("MMM yyyy", French)),
                        Revenue = row?.Revenue ?? 0m,
                        OrderCount = row?.Count ?? 0
                    };
                })
                .ToList();
        }

        /// <summary>Les 10 dernières commandes, tous statuts confondus (projection : pas de lignes chargées).</summary>
        private async Task<IReadOnlyList<RecentOrderItem>> GetRecentOrdersAsync() =>
            await _context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.Id)
                .Take(RecentOrdersCount)
                .Select(o => new RecentOrderItem
                {
                    Id = o.Id,
                    OrderDate = o.OrderDate,
                    CustomerName = o.User != null ? o.User.FullName : "(client supprimé)",
                    TotalAmount = o.TotalAmount,
                    Status = o.Status
                })
                .ToListAsync();

        /// <summary>
        /// Top 5 des produits : quantités réellement commandées (OrderItem.Quantity) et montant
        /// au prix figé de la commande (UnitPrice), commandes « Annulée » exclues
        /// (leur stock a été remis : ce ne sont pas des ventes).
        /// </summary>
        private async Task<IReadOnlyList<TopProductItem>> GetTopProductsAsync() =>
            await _context.OrderItems
                .AsNoTracking()
                .Where(oi => oi.Order!.Status != OrderStatuses.Cancelled)
                .GroupBy(oi => new { oi.ProductId, oi.Product!.Name })
                .Select(g => new TopProductItem
                {
                    ProductId = g.Key.ProductId,
                    Name = g.Key.Name,
                    Quantity = g.Sum(oi => oi.Quantity),
                    Revenue = g.Sum(oi => oi.Quantity * oi.UnitPrice)
                })
                .OrderByDescending(p => p.Quantity)
                .ThenByDescending(p => p.Revenue)
                .ThenBy(p => p.Name)
                .Take(TopProductsCount)
                .ToListAsync();
    }
}
