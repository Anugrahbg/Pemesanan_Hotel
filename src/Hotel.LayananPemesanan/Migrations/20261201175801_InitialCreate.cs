using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Hotel.LayananPemesanan.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Kamar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nomor = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Tipe = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Kapasitas = table.Column<int>(type: "int", nullable: false),
                    HargaPerMalam = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kamar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Pemesanan",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KodePemesanan = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    KamarId = table.Column<int>(type: "int", nullable: false),
                    NamaTamu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EmailTamu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TanggalMasuk = table.Column<DateOnly>(type: "date", nullable: false),
                    TanggalKeluar = table.Column<DateOnly>(type: "date", nullable: false),
                    TotalHarga = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IdPembayaran = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DibuatPada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DibuatMelalui = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pemesanan", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pemesanan_Kamar_KamarId",
                        column: x => x.KamarId,
                        principalTable: "Kamar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KamarTerpakai",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KamarId = table.Column<int>(type: "int", nullable: false),
                    Tanggal = table.Column<DateOnly>(type: "date", nullable: false),
                    PemesananId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KamarTerpakai", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KamarTerpakai_Pemesanan_PemesananId",
                        column: x => x.PemesananId,
                        principalTable: "Pemesanan",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Kamar",
                columns: new[] { "Id", "HargaPerMalam", "Kapasitas", "Nomor", "Tipe" },
                values: new object[,]
                {
                    { 1, 350000m, 2, "101", "Standar" },
                    { 2, 350000m, 2, "102", "Standar" },
                    { 3, 550000m, 3, "201", "Deluxe" },
                    { 4, 550000m, 3, "202", "Deluxe" },
                    { 5, 1200000m, 4, "301", "Suite" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Kamar_Nomor",
                table: "Kamar",
                column: "Nomor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KamarTerpakai_KamarId_Tanggal",
                table: "KamarTerpakai",
                columns: new[] { "KamarId", "Tanggal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KamarTerpakai_PemesananId",
                table: "KamarTerpakai",
                column: "PemesananId");

            migrationBuilder.CreateIndex(
                name: "IX_Pemesanan_KamarId",
                table: "Pemesanan",
                column: "KamarId");

            migrationBuilder.CreateIndex(
                name: "IX_Pemesanan_KodePemesanan",
                table: "Pemesanan",
                column: "KodePemesanan",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KamarTerpakai");

            migrationBuilder.DropTable(
                name: "Pemesanan");

            migrationBuilder.DropTable(
                name: "Kamar");
        }
    }
}
