using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Catalogos.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCamposAffinityACatalogoDetalles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoAffinity",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JsonAffinity",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "nvarchar(max)",
                maxLength: 2147483647,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoAffinity",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropColumn(
                name: "JsonAffinity",
                schema: "Sistema",
                table: "CatalogoDetalles");
        }
    }
}
