using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dripyard.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSelectedSizeToShoppingCart : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SelectedSize",
                table: "ShoppingCarts",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SelectedSize",
                table: "ShoppingCarts");
        }
    }
}
