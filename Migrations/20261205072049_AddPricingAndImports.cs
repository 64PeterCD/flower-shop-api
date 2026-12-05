using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FlowerShop.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingAndImports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CostPrice",
                table: "Products",
                type: "numeric(18,0)",
                precision: 18,
                scale: 0,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "Products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "PriceUpdatedAt",
                table: "Products",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "Products",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "bó");

            migrationBuilder.CreateTable(
                name: "ImportReceipts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ImportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Supplier = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportReceipts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImportLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ReceiptId = table.Column<int>(type: "integer", nullable: false),
                    ProductId = table.Column<int>(type: "integer", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    CostPrice = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: true),
                    SalePrice = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    PreviousSalePrice = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: false),
                    PreviousCostPrice = table.Column<decimal>(type: "numeric(18,0)", precision: 18, scale: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ImportLines_ImportReceipts_ReceiptId",
                        column: x => x.ReceiptId,
                        principalTable: "ImportReceipts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ImportLines_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Description", "Name", "PetalColor", "Slug" },
                values: new object[] { 5, "Mua lẻ từng cành, tự phối theo ý mình.", "Hoa cành", "#e05a7a", "hoa-canh" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "bó" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "bó" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "bó" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "giỏ" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "hộp" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "kệ" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "kệ" });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "CostPrice", "IsHidden", "PriceUpdatedAt", "Unit" },
                values: new object[] { null, false, null, "bó" });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CategoryId", "CostPrice", "Description", "Featured", "Flowers", "IsHidden", "Name", "PetalColor", "Price", "PriceUpdatedAt", "Stock", "Unit" },
                values: new object[,]
                {
                    { 101, 5, 7000m, "Hoa hồng đỏ thân dài, cánh dày, nở bền.", false, "Hồng đỏ", false, "Hồng đỏ Đà Lạt", "#c2274b", 12000m, new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Utc), 120, "cành" },
                    { 102, 5, 8000m, "Sắc kem nhẹ nhàng, hợp phối bó cưới.", false, "Hồng kem", false, "Hồng kem", "#f0d9bd", 14000m, new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Utc), 80, "cành" },
                    { 103, 5, 9000m, "Bông tròn đầy, giữ tươi lâu.", false, "Cúc mẫu đơn", false, "Cúc mẫu đơn trắng", "#ece8dc", 15000m, new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Utc), 60, "cành" },
                    { 104, 5, 15000m, "Bông lớn, rực rỡ, một cành đã đẹp.", false, "Hướng dương", false, "Hướng dương", "#f2b01e", 25000m, new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Utc), 40, "cành" },
                    { 105, 5, 24000m, "Tulip nhập theo mùa, số lượng ít.", false, "Tulip", false, "Tulip hồng", "#f09ab5", 35000m, new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Utc), 30, "cành" },
                    { 106, 5, 26000m, "Một cành là một chùm hoa lớn.", false, "Cẩm tú cầu xanh", false, "Cẩm tú cầu xanh", "#8fa8e8", 40000m, new DateTime(2026, 12, 5, 0, 0, 0, 0, DateTimeKind.Utc), 25, "cành" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ImportLines_ProductId",
                table: "ImportLines",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportLines_ReceiptId",
                table: "ImportLines",
                column: "ReceiptId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportReceipts_ImportDate",
                table: "ImportReceipts",
                column: "ImportDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ImportLines");

            migrationBuilder.DropTable(
                name: "ImportReceipts");

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 101);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 102);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 103);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 104);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 105);

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 106);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DropColumn(
                name: "CostPrice",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsHidden",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PriceUpdatedAt",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "Products");
        }
    }
}
