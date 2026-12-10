using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowerShop.Api.Migrations
{
    /// <inheritdoc />
    public partial class LogoVaDoanhThu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LogoUrl",
                table: "ShopSettings",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FinalAmount",
                table: "Orders",
                type: "numeric(12,0)",
                precision: 12,
                scale: 0,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SoldAt",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ShopSettings",
                keyColumn: "Id",
                keyValue: 1,
                column: "LogoUrl",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_SoldAt",
                table: "Orders",
                column: "SoldAt");

            // Đơn đã bán trước khi có cột SoldAt: lấy lần cập nhật cuối làm thời điểm bán.
            migrationBuilder.Sql("""
                UPDATE "Orders" SET "SoldAt" = "UpdatedAt"
                WHERE "Status" <> 'Cancelled' AND ("IsPaid" OR "Status" = 'Completed')
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_SoldAt",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "LogoUrl",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "FinalAmount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "SoldAt",
                table: "Orders");
        }
    }
}
