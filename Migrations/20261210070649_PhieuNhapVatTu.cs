using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowerShop.Api.Migrations
{
    /// <inheritdoc />
    public partial class PhieuNhapVatTu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ImportLines_ProductOptions_OptionId",
                table: "ImportLines");

            migrationBuilder.AlterColumn<int>(
                name: "OptionId",
                table: "ImportLines",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "Group",
                table: "ImportLines",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ItemName",
                table: "ImportLines",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "OptionName",
                table: "ImportLines",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            // Dòng phiếu cũ: đều là hàng trong bảng giá, chụp lại tên.
            migrationBuilder.Sql("""
                UPDATE "ImportLines" l SET
                    "Group" = 'Goods',
                    "ItemName" = p."Name",
                    "OptionName" = upper(left(o."Unit", 1)) || substr(o."Unit", 2) || coalesce(' ' || o."Label", '')
                FROM "ProductOptions" o JOIN "Products" p ON p."Id" = o."ProductId"
                WHERE l."OptionId" = o."Id"
                """);

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Description", "Name", "PetalColor", "Slug" },
                values: new object[] { 7, "Gấu bông, bình cắm, thiệp và quà đi kèm.", "Phụ kiện & quà", "#c9a0dc", "phu-kien" });

            migrationBuilder.AddForeignKey(
                name: "FK_ImportLines_ProductOptions_OptionId",
                table: "ImportLines",
                column: "OptionId",
                principalTable: "ProductOptions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ImportLines_ProductOptions_OptionId",
                table: "ImportLines");

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DropColumn(
                name: "Group",
                table: "ImportLines");

            migrationBuilder.DropColumn(
                name: "ItemName",
                table: "ImportLines");

            migrationBuilder.DropColumn(
                name: "OptionName",
                table: "ImportLines");

            migrationBuilder.AlterColumn<int>(
                name: "OptionId",
                table: "ImportLines",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ImportLines_ProductOptions_OptionId",
                table: "ImportLines",
                column: "OptionId",
                principalTable: "ProductOptions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
