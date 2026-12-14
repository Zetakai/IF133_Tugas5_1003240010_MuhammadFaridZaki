using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvenToko.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddProductAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Products",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "UpdatedBy",
                table: "Products",
                type: "TEXT",
                maxLength: 30,
                nullable: true);

            // produk lama (bukan data contoh) yang udah ada di database dikasih tanggal hari ini,
            // biar ga ketulis tahun 0001
            migrationBuilder.Sql("UPDATE Products SET UpdatedAt = datetime('now') WHERE UpdatedAt LIKE '0001-01-01%';");

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "UpdatedAt", "UpdatedBy" },
                values: new object[] { new DateTime(2026, 10, 26, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "UpdatedAt", "UpdatedBy" },
                values: new object[] { new DateTime(2026, 10, 26, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "UpdatedAt", "UpdatedBy" },
                values: new object[] { new DateTime(2026, 10, 26, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "UpdatedAt", "UpdatedBy" },
                values: new object[] { new DateTime(2026, 10, 26, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.UpdateData(
                table: "Products",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "UpdatedAt", "UpdatedBy" },
                values: new object[] { new DateTime(2026, 10, 26, 0, 0, 0, 0, DateTimeKind.Utc), null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "Products");
        }
    }
}
