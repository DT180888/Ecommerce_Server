using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce_API.Migrations
{
    /// <inheritdoc />
    public partial class AddEnterpriseCustomersAndActivities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CustomerNotes_AspNetUsers_UserId",
                schema: "ecom",
                table: "CustomerNotes");

            migrationBuilder.DropForeignKey(
                name: "FK_SupportTickets_AspNetUsers_UserId",
                schema: "ecom",
                table: "SupportTickets");

            migrationBuilder.AddColumn<long>(
                name: "CustomerId",
                schema: "ecom",
                table: "UserLoyaltyProfiles",
                type: "bigint",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                schema: "ecom",
                table: "SupportTickets",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AddColumn<long>(
                name: "CustomerId",
                schema: "ecom",
                table: "SupportTickets",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CustomerId",
                schema: "ecom",
                table: "Orders",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "CustomerId",
                schema: "ecom",
                table: "CustomerRfmScores",
                type: "bigint",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                schema: "ecom",
                table: "CustomerNotes",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450);

            migrationBuilder.AddColumn<long>(
                name: "CustomerId",
                schema: "ecom",
                table: "CustomerNotes",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Customers",
                schema: "ecom",
                columns: table => new
                {
                    CustomerId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    CustomerType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Individual"),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Storefront"),
                    Gender = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                    TotalSpendMinor = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    TotalOrdersCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    FirstSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()"),
                    LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()"),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()"),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.CustomerId);
                    table.ForeignKey(
                        name: "FK_Customers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "CustomerActivities",
                schema: "ecom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MetadataJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    PerformedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerActivities_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalSchema: "ecom",
                        principalTable: "Customers",
                        principalColumn: "CustomerId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserLoyaltyProfiles_CustomerId",
                schema: "ecom",
                table: "UserLoyaltyProfiles",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_SupportTickets_CustomerId_Status",
                schema: "ecom",
                table: "SupportTickets",
                columns: new[] { "CustomerId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CustomerId",
                schema: "ecom",
                table: "Orders",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerRfmScores_CustomerId",
                schema: "ecom",
                table: "CustomerRfmScores",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNotes_CustomerId_IsPinned_CreatedAt",
                schema: "ecom",
                table: "CustomerNotes",
                columns: new[] { "CustomerId", "IsPinned", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerActivities_CustomerId_CreatedAt",
                schema: "ecom",
                table: "CustomerActivities",
                columns: new[] { "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerActivities_EventType_CreatedAt",
                schema: "ecom",
                table: "CustomerActivities",
                columns: new[] { "EventType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerActivities_UserId",
                schema: "ecom",
                table: "CustomerActivities",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Email",
                schema: "ecom",
                table: "Customers",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_IsDeleted_LastSeenAt",
                schema: "ecom",
                table: "Customers",
                columns: new[] { "IsDeleted", "LastSeenAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_Phone",
                schema: "ecom",
                table: "Customers",
                column: "Phone");

            migrationBuilder.CreateIndex(
                name: "IX_Customers_UserId",
                schema: "ecom",
                table: "Customers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerNotes_AspNetUsers_UserId",
                schema: "ecom",
                table: "CustomerNotes",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerNotes_Customers_CustomerId",
                schema: "ecom",
                table: "CustomerNotes",
                column: "CustomerId",
                principalSchema: "ecom",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerRfmScores_Customers_CustomerId",
                schema: "ecom",
                table: "CustomerRfmScores",
                column: "CustomerId",
                principalSchema: "ecom",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Customers_CustomerId",
                schema: "ecom",
                table: "Orders",
                column: "CustomerId",
                principalSchema: "ecom",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_SupportTickets_AspNetUsers_UserId",
                schema: "ecom",
                table: "SupportTickets",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_SupportTickets_Customers_CustomerId",
                schema: "ecom",
                table: "SupportTickets",
                column: "CustomerId",
                principalSchema: "ecom",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_UserLoyaltyProfiles_Customers_CustomerId",
                schema: "ecom",
                table: "UserLoyaltyProfiles",
                column: "CustomerId",
                principalSchema: "ecom",
                principalTable: "Customers",
                principalColumn: "CustomerId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CustomerNotes_AspNetUsers_UserId",
                schema: "ecom",
                table: "CustomerNotes");

            migrationBuilder.DropForeignKey(
                name: "FK_CustomerNotes_Customers_CustomerId",
                schema: "ecom",
                table: "CustomerNotes");

            migrationBuilder.DropForeignKey(
                name: "FK_CustomerRfmScores_Customers_CustomerId",
                schema: "ecom",
                table: "CustomerRfmScores");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Customers_CustomerId",
                schema: "ecom",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_SupportTickets_AspNetUsers_UserId",
                schema: "ecom",
                table: "SupportTickets");

            migrationBuilder.DropForeignKey(
                name: "FK_SupportTickets_Customers_CustomerId",
                schema: "ecom",
                table: "SupportTickets");

            migrationBuilder.DropForeignKey(
                name: "FK_UserLoyaltyProfiles_Customers_CustomerId",
                schema: "ecom",
                table: "UserLoyaltyProfiles");

            migrationBuilder.DropTable(
                name: "CustomerActivities",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "Customers",
                schema: "ecom");

            migrationBuilder.DropIndex(
                name: "IX_UserLoyaltyProfiles_CustomerId",
                schema: "ecom",
                table: "UserLoyaltyProfiles");

            migrationBuilder.DropIndex(
                name: "IX_SupportTickets_CustomerId_Status",
                schema: "ecom",
                table: "SupportTickets");

            migrationBuilder.DropIndex(
                name: "IX_Orders_CustomerId",
                schema: "ecom",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_CustomerRfmScores_CustomerId",
                schema: "ecom",
                table: "CustomerRfmScores");

            migrationBuilder.DropIndex(
                name: "IX_CustomerNotes_CustomerId_IsPinned_CreatedAt",
                schema: "ecom",
                table: "CustomerNotes");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                schema: "ecom",
                table: "UserLoyaltyProfiles");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                schema: "ecom",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                schema: "ecom",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                schema: "ecom",
                table: "CustomerRfmScores");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                schema: "ecom",
                table: "CustomerNotes");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                schema: "ecom",
                table: "SupportTickets",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                schema: "ecom",
                table: "CustomerNotes",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CustomerNotes_AspNetUsers_UserId",
                schema: "ecom",
                table: "CustomerNotes",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SupportTickets_AspNetUsers_UserId",
                schema: "ecom",
                table: "SupportTickets",
                column: "UserId",
                principalSchema: "dbo",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
