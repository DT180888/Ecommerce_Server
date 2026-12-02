using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce_API.Migrations
{
    /// <inheritdoc />
    public partial class Add_Orders_CreatedAt_Status_Index : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Orders_CreatedAt_Status",
                schema: "ecom",
                table: "Orders",
                columns: new[] { "CreatedAt", "Status" })
                .Annotation("SqlServer:Include", new[] { "TotalMinor", "UserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_CreatedAt_Status",
                schema: "ecom",
                table: "Orders");
        }
    }
}
