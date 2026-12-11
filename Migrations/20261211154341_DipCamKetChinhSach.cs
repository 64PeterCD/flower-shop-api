using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowerShop.Api.Migrations
{
    /// <inheritdoc />
    public partial class DipCamKetChinhSach : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "GoogleRating",
                table: "ShopSettings",
                type: "numeric(2,1)",
                precision: 2,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GoogleReviewCount",
                table: "ShopSettings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Highlights",
                table: "ShopSettings",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Policy",
                table: "ShopSettings",
                type: "character varying(6000)",
                maxLength: 6000,
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "Occasions",
                table: "Products",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");

            migrationBuilder.UpdateData(
                table: "ShopSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "GoogleRating", "GoogleReviewCount", "Highlights", "Policy" },
                values: new object[] { null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GoogleRating",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "GoogleReviewCount",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "Highlights",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "Policy",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "Occasions",
                table: "Products");
        }
    }
}
