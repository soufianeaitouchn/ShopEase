using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ShopEase.Web.Migrations
{
    /// <inheritdoc />
    public partial class SeedCatalogData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "name",
                table: "Categories",
                newName: "Name");

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Description", "Name" },
                values: new object[,]
                {
                    { 1, "Téléphones, casques, accessoires", "Électronique" },
                    { 2, "Mode homme et femme", "Vêtements" },
                    { 3, "Décoration et cuisine", "Maison" }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CategoryId", "Description", "ImageUrl", "Name", "Price", "Stock" },
                values: new object[,]
                {
                    { 1, 1, "Casque sans fil avec réduction de bruit", "https://placehold.co/400x300?text=Casque", "Casque Bluetooth", 299.99m, 25 },
                    { 2, 1, "Souris ergonomique rechargeable", "https://placehold.co/400x300?text=Souris", "Souris sans fil", 89.99m, 50 },
                    { 3, 2, "T-shirt 100% coton, plusieurs couleurs", "https://placehold.co/400x300?text=T-shirt", "T-shirt coton", 79.00m, 100 },
                    { 4, 2, "Veste en jean classique", "https://placehold.co/400x300?text=Veste", "Veste en jean", 349.00m, 15 },
                    { 5, 3, "Lampe LED avec variateur", "https://placehold.co/400x300?text=Lampe", "Lampe de bureau", 149.50m, 30 },
                    { 6, 3, "Lot de 4 tasses en céramique", "https://placehold.co/400x300?text=Tasses", "Set de tasses", 120.00m, 40 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Categories",
                newName: "name");
        }
    }
}
