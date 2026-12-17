using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigiSistemi.Migrations
{
    /// <inheritdoc />
    public partial class RandevuSureVeUcret : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SureDakika",
                table: "Randevular",
                type: "int",
                nullable: false,
                defaultValue: 0);


            migrationBuilder.AddColumn<decimal>(
                name: "Ucret",
                table: "Randevular",
                type: "decimal(10,2)",
                nullable: false,
                defaultValue: 0m);

            // Eski randevuların süre ve ücretini hizmetlerinden doldurur
            migrationBuilder.Sql("UPDATE r SET r.SureDakika = h.SureDakika, r.Ucret = h.Ucret FROM Randevular r INNER JOIN Hizmetler h ON r.HizmetId = h.Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SureDakika",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "Ucret",
                table: "Randevular");
        }
    }
}
