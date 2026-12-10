using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowerShop.Api.Migrations
{
    /// <inheritdoc />
    public partial class TaiKhoanNhanTien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BankAccount",
                table: "ShopSettings",
                type: "character varying(19)",
                maxLength: 19,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankBin",
                table: "ShopSettings",
                type: "character varying(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "ShopSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "BankAccount", "BankBin" },
                values: new object[] { null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BankAccount",
                table: "ShopSettings");

            migrationBuilder.DropColumn(
                name: "BankBin",
                table: "ShopSettings");
        }
    }
}
