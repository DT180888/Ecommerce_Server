using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce_API.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCrossSchemaNavigations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CartRecoveryLogs_AspNetUsers_UserId')
    ALTER TABLE [crm].[CartRecoveryLogs] DROP CONSTRAINT [FK_CartRecoveryLogs_AspNetUsers_UserId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CartRecoveryLogs_Carts_CartId')
    ALTER TABLE [crm].[CartRecoveryLogs] DROP CONSTRAINT [FK_CartRecoveryLogs_Carts_CartId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CustomerNotes_AspNetUsers_UserId')
    ALTER TABLE [crm].[CustomerNotes] DROP CONSTRAINT [FK_CustomerNotes_AspNetUsers_UserId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CustomerRfmScores_AspNetUsers_UserId')
    ALTER TABLE [crm].[CustomerRfmScores] DROP CONSTRAINT [FK_CustomerRfmScores_AspNetUsers_UserId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Customers_AspNetUsers_UserId')
    ALTER TABLE [crm].[Customers] DROP CONSTRAINT [FK_Customers_AspNetUsers_UserId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_LoyaltyPointLedger_AspNetUsers_UserId')
    ALTER TABLE [crm].[LoyaltyPointLedger] DROP CONSTRAINT [FK_LoyaltyPointLedger_AspNetUsers_UserId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_LoyaltyPointLedger_Orders_OrderId')
    ALTER TABLE [crm].[LoyaltyPointLedger] DROP CONSTRAINT [FK_LoyaltyPointLedger_Orders_OrderId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Orders_Customers_CustomerId')
    ALTER TABLE [ecom].[Orders] DROP CONSTRAINT [FK_Orders_Customers_CustomerId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_RmaRequests_OrderItems_OrderItemId')
    ALTER TABLE [crm].[RmaRequests] DROP CONSTRAINT [FK_RmaRequests_OrderItems_OrderItemId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_RmaRequests_Orders_OrderId')
    ALTER TABLE [crm].[RmaRequests] DROP CONSTRAINT [FK_RmaRequests_Orders_OrderId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_SupportTickets_AspNetUsers_UserId')
    ALTER TABLE [crm].[SupportTickets] DROP CONSTRAINT [FK_SupportTickets_AspNetUsers_UserId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_SupportTickets_Orders_OrderId')
    ALTER TABLE [crm].[SupportTickets] DROP CONSTRAINT [FK_SupportTickets_Orders_OrderId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_UserCustomerTags_AspNetUsers_UserId')
    ALTER TABLE [crm].[UserCustomerTags] DROP CONSTRAINT [FK_UserCustomerTags_AspNetUsers_UserId];
IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_UserLoyaltyProfiles_AspNetUsers_UserId')
    ALTER TABLE [crm].[UserLoyaltyProfiles] DROP CONSTRAINT [FK_UserLoyaltyProfiles_AspNetUsers_UserId];

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RmaRequests_OrderItemId' AND object_id = OBJECT_ID('crm.RmaRequests'))
    DROP INDEX [IX_RmaRequests_OrderItemId] ON [crm].[RmaRequests];

IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('crm.SupportTickets') AND name = 'OrderNumber')
    ALTER TABLE [crm].[SupportTickets] ADD [OrderNumber] NVARCHAR(100) NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_SupportTickets_OrderNumber' AND object_id = OBJECT_ID('crm.SupportTickets'))
    CREATE NONCLUSTERED INDEX [IX_SupportTickets_OrderNumber] ON [crm].[SupportTickets]([OrderNumber]);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SupportTickets_OrderNumber",
                schema: "crm",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "OrderNumber",
                schema: "crm",
                table: "SupportTickets");

            migrationBuilder.CreateIndex(
                name: "IX_RmaRequests_OrderItemId",
                schema: "crm",
                table: "RmaRequests",
                column: "OrderItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_CartRecoveryLogs_AspNetUsers_UserId",
                schema: "crm",
                table: "CartRecoveryLogs",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CartRecoveryLogs_Carts_CartId",
                schema: "crm",
                table: "CartRecoveryLogs",
                column: "CartId",
                principalSchema: "ecom",
                principalTable: "Carts",
                principalColumn: "CartId",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerNotes_AspNetUsers_UserId",
                schema: "crm",
                table: "CustomerNotes",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerRfmScores_AspNetUsers_UserId",
                schema: "crm",
                table: "CustomerRfmScores",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_AspNetUsers_UserId",
                schema: "crm",
                table: "Customers",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_LoyaltyPointLedger_AspNetUsers_UserId",
                schema: "crm",
                table: "LoyaltyPointLedger",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LoyaltyPointLedger_Orders_OrderId",
                schema: "crm",
                table: "LoyaltyPointLedger",
                column: "OrderId",
                principalSchema: "ecom",
                principalTable: "Orders",
                principalColumn: "OrderId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Customers_CustomerId",
                schema: "ecom",
                table: "Orders",
                column: "CustomerId",
                principalSchema: "crm",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_RmaRequests_OrderItems_OrderItemId",
                schema: "crm",
                table: "RmaRequests",
                column: "OrderItemId",
                principalSchema: "ecom",
                principalTable: "OrderItems",
                principalColumn: "OrderItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_RmaRequests_Orders_OrderId",
                schema: "crm",
                table: "RmaRequests",
                column: "OrderId",
                principalSchema: "ecom",
                principalTable: "Orders",
                principalColumn: "OrderId");

            migrationBuilder.AddForeignKey(
                name: "FK_SupportTickets_AspNetUsers_UserId",
                schema: "crm",
                table: "SupportTickets",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_SupportTickets_Orders_OrderId",
                schema: "crm",
                table: "SupportTickets",
                column: "OrderId",
                principalSchema: "ecom",
                principalTable: "Orders",
                principalColumn: "OrderId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_UserCustomerTags_AspNetUsers_UserId",
                schema: "crm",
                table: "UserCustomerTags",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UserLoyaltyProfiles_AspNetUsers_UserId",
                schema: "crm",
                table: "UserLoyaltyProfiles",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
