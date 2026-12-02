using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerce_API.Migrations
{
    /// <inheritdoc />
    public partial class Add_Crm_Phase1_Tables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "RepliedAt",
                schema: "ecom",
                table: "ProductReview",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepliedByAdminId",
                schema: "ecom",
                table: "ProductReview",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepliedByName",
                schema: "ecom",
                table: "ProductReview",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReplyMessage",
                schema: "ecom",
                table: "ProductReview",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CartRecoveryLogs",
                schema: "ecom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CartId = table.Column<long>(type: "bigint", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Email"),
                    TriggerType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "ManualAdmin"),
                    CouponCodeAttached = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()"),
                    IsRecovered = table.Column<bool>(type: "bit", nullable: false),
                    RecoveredOrderId = table.Column<long>(type: "bigint", nullable: true),
                    RecoveredAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CartRecoveryLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CartRecoveryLogs_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CartRecoveryLogs_Carts_CartId",
                        column: x => x.CartId,
                        principalSchema: "ecom",
                        principalTable: "Carts",
                        principalColumn: "CartId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerNotes",
                schema: "ecom",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AuthorAdminId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AuthorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "General"),
                    IsPinned = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomerNotes_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomerTags",
                schema: "ecom",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ColorHex = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "#71717A"),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomerTags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserCustomerTags",
                schema: "ecom",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TagId = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "sysutcdatetime()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserCustomerTags", x => new { x.UserId, x.TagId });
                    table.ForeignKey(
                        name: "FK_UserCustomerTags_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalSchema: "dbo",
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserCustomerTags_CustomerTags_TagId",
                        column: x => x.TagId,
                        principalSchema: "ecom",
                        principalTable: "CustomerTags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CartRecoveryLogs_CartId_SentAt",
                schema: "ecom",
                table: "CartRecoveryLogs",
                columns: new[] { "CartId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CartRecoveryLogs_UserId_IsRecovered",
                schema: "ecom",
                table: "CartRecoveryLogs",
                columns: new[] { "UserId", "IsRecovered" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerNotes_UserId_IsPinned_CreatedAt",
                schema: "ecom",
                table: "CustomerNotes",
                columns: new[] { "UserId", "IsPinned", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerTags_Name",
                schema: "ecom",
                table: "CustomerTags",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserCustomerTags_TagId",
                schema: "ecom",
                table: "UserCustomerTags",
                column: "TagId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CartRecoveryLogs",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "CustomerNotes",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "UserCustomerTags",
                schema: "ecom");

            migrationBuilder.DropTable(
                name: "CustomerTags",
                schema: "ecom");

            migrationBuilder.DropColumn(
                name: "RepliedAt",
                schema: "ecom",
                table: "ProductReview");

            migrationBuilder.DropColumn(
                name: "RepliedByAdminId",
                schema: "ecom",
                table: "ProductReview");

            migrationBuilder.DropColumn(
                name: "RepliedByName",
                schema: "ecom",
                table: "ProductReview");

            migrationBuilder.DropColumn(
                name: "ReplyMessage",
                schema: "ecom",
                table: "ProductReview");
        }
    }
}
