using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce_API.Migrations
{
    /// <inheritdoc />
    public partial class Add_Crm_Phase3_Tables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AutomationTriggers",
                schema: "ecom",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TriggerName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Birthday"),
                    Channel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Email"),
                    TemplateContent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CouponCodeTemplate = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomationTriggers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CustomerRfmScores",
                schema: "ecom",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LastOrderDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecencyDays = table.Column<int>(type: "int", nullable: false),
                    OrderCount = table.Column<int>(type: "int", nullable: false),
                    TotalSpendMinor = table.Column<long>(type: "bigint", nullable: false),
                    RScore = table.Column<int>(type: "int", nullable: false),
                    FScore = table.Column<int>(type: "int", nullable: false),
                    MScore = table.Column<int>(type: "int", nullable: false),
                    SegmentKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "NewCustomer"),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerRfmScores", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_CustomerRfmScores_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AutomationTriggers_EventType_IsEnabled",
                schema: "ecom",
                table: "AutomationTriggers",
                columns: new[] { "EventType", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerRfmScores_RScore_FScore_MScore",
                schema: "ecom",
                table: "CustomerRfmScores",
                columns: new[] { "RScore", "FScore", "MScore" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerRfmScores_SegmentKey",
                schema: "ecom",
                table: "CustomerRfmScores",
                column: "SegmentKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AutomationTriggers",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "CustomerRfmScores",
                schema: "ecom");
        }
    }
}
