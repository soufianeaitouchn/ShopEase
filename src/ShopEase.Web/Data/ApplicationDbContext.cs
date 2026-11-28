using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShopEase.Web.Models;

namespace ShopEase.Web.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // ===== Données de test =====
            builder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Électronique", Description = "Téléphones, casques, accessoires" },
                new Category { Id = 2, Name = "Vêtements", Description = "Mode homme et femme" },
                new Category { Id = 3, Name = "Maison", Description = "Décoration et cuisine" }
            );

            builder.Entity<Product>().HasData(
                new Product { Id = 1, Name = "Casque Bluetooth", Description = "Casque sans fil avec réduction de bruit", Price = 299.99m, Stock = 25, ImageUrl = "https://placehold.co/400x300?text=Casque", CategoryId = 1 },
                new Product { Id = 2, Name = "Souris sans fil", Description = "Souris ergonomique rechargeable", Price = 89.99m, Stock = 50, ImageUrl = "https://placehold.co/400x300?text=Souris", CategoryId = 1 },
                new Product { Id = 3, Name = "T-shirt coton", Description = "T-shirt 100% coton, plusieurs couleurs", Price = 79.00m, Stock = 100, ImageUrl = "https://placehold.co/400x300?text=T-shirt", CategoryId = 2 },
                new Product { Id = 4, Name = "Veste en jean", Description = "Veste en jean classique", Price = 349.00m, Stock = 15, ImageUrl = "https://placehold.co/400x300?text=Veste", CategoryId = 2 },
                new Product { Id = 5, Name = "Lampe de bureau", Description = "Lampe LED avec variateur", Price = 149.50m, Stock = 30, ImageUrl = "https://placehold.co/400x300?text=Lampe", CategoryId = 3 },
                new Product { Id = 6, Name = "Set de tasses", Description = "Lot de 4 tasses en céramique", Price = 120.00m, Stock = 40, ImageUrl = "https://placehold.co/400x300?text=Tasses", CategoryId = 3 }
            );
        }
    }
}