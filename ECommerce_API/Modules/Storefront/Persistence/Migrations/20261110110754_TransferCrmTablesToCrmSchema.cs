using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce_API.Migrations
{
    /// <inheritdoc />
    public partial class TransferCrmTablesToCrmSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "crm");

            migrationBuilder.Sql(@"
                DECLARE @tables TABLE (name NVARCHAR(128));
                INSERT INTO @tables VALUES 
                ('Customers'), ('CustomerActivities'), ('CustomerNotes'), ('CustomerTags'),
                ('UserCustomerTags'), ('SupportTickets'), ('TicketMessages'), ('RmaRequests'),
                ('UserLoyaltyProfiles'), ('LoyaltyPointLedger'), ('CustomerRfmScores'),
                ('AutomationTriggers'), ('CartRecoveryLogs');

                DECLARE @tbl NVARCHAR(128);
                DECLARE cur CURSOR FOR SELECT name FROM @tables;
                OPEN cur;
                FETCH NEXT FROM cur INTO @tbl;
                WHILE @@FETCH_STATUS = 0
                BEGIN
                    IF EXISTS (SELECT * FROM sys.tables t JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = 'ecom' AND t.name = @tbl)
                    BEGIN
                        DECLARE @stmt NVARCHAR(MAX) = 'ALTER SCHEMA crm TRANSFER ecom.' + QUOTENAME(@tbl);
                        EXEC sp_executesql @stmt;
                    END
                    FETCH NEXT FROM cur INTO @tbl;
                END
                CLOSE cur;
                DEALLOCATE cur;
                ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "UserLoyaltyProfiles",
                schema: "crm",
                newName: "UserLoyaltyProfiles",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "UserCustomerTags",
                schema: "crm",
                newName: "UserCustomerTags",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "TicketMessages",
                schema: "crm",
                newName: "TicketMessages",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "SupportTickets",
                schema: "crm",
                newName: "SupportTickets",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "RmaRequests",
                schema: "crm",
                newName: "RmaRequests",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "LoyaltyPointLedger",
                schema: "crm",
                newName: "LoyaltyPointLedger",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "CustomerTags",
                schema: "crm",
                newName: "CustomerTags",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "Customers",
                schema: "crm",
                newName: "Customers",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "CustomerRfmScores",
                schema: "crm",
                newName: "CustomerRfmScores",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "CustomerNotes",
                schema: "crm",
                newName: "CustomerNotes",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "CustomerActivities",
                schema: "crm",
                newName: "CustomerActivities",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "CartRecoveryLogs",
                schema: "crm",
                newName: "CartRecoveryLogs",
                newSchema: "ecom");

            migrationBuilder.RenameTable(
                name: "AutomationTriggers",
                schema: "crm",
                newName: "AutomationTriggers",
                newSchema: "ecom");
        }
    }
}
