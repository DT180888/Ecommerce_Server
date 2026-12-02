using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce_API.Modules.Storefront.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnifyStorefrontSchemaToEcom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'AspNetUsers')
    ALTER SCHEMA ecom TRANSFER dbo.AspNetUsers;
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'AspNetRoles')
    ALTER SCHEMA ecom TRANSFER dbo.AspNetRoles;
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'AspNetUserRoles')
    ALTER SCHEMA ecom TRANSFER dbo.AspNetUserRoles;
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'AspNetUserClaims')
    ALTER SCHEMA ecom TRANSFER dbo.AspNetUserClaims;
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'AspNetRoleClaims')
    ALTER SCHEMA ecom TRANSFER dbo.AspNetRoleClaims;
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'AspNetUserLogins')
    ALTER SCHEMA ecom TRANSFER dbo.AspNetUserLogins;
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'dbo' AND TABLE_NAME = 'AspNetUserTokens')
    ALTER SCHEMA ecom TRANSFER dbo.AspNetUserTokens;

IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = 'ecom' AND TABLE_NAME = 'Shipment')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Shipment_Orders_OrderId')
        ALTER TABLE [ecom].[Shipment] DROP CONSTRAINT [FK_Shipment_Orders_OrderId];
    EXEC sp_rename 'ecom.Shipment', 'Shipments';
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Shipments_Orders_OrderId')
        ALTER TABLE [ecom].[Shipments] ADD CONSTRAINT [FK_Shipments_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [ecom].[Orders]([OrderId]) ON DELETE CASCADE;
END
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Shipments_Orders_OrderId",
                schema: "ecom",
                table: "Shipments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Shipments",
                schema: "ecom",
                table: "Shipments");

            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.RenameTable(
                name: "AspNetUserTokens",
                schema: "ecom",
                newName: "AspNetUserTokens",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "AspNetUsers",
                schema: "ecom",
                newName: "AspNetUsers",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "AspNetUserRoles",
                schema: "ecom",
                newName: "AspNetUserRoles",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "AspNetUserLogins",
                schema: "ecom",
                newName: "AspNetUserLogins",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "AspNetUserClaims",
                schema: "ecom",
                newName: "AspNetUserClaims",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "AspNetRoles",
                schema: "ecom",
                newName: "AspNetRoles",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "AspNetRoleClaims",
                schema: "ecom",
                newName: "AspNetRoleClaims",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "Shipments",
                schema: "ecom",
                newName: "Shipment",
                newSchema: "ecom");

            migrationBuilder.RenameIndex(
                name: "IX_Shipments_OrderId",
                schema: "ecom",
                table: "Shipment",
                newName: "IX_Shipment_OrderId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Shipment",
                schema: "ecom",
                table: "Shipment",
                column: "ShipmentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Shipment_Orders_OrderId",
                schema: "ecom",
                table: "Shipment",
                column: "OrderId",
                principalSchema: "ecom",
                principalTable: "Orders",
                principalColumn: "OrderId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
