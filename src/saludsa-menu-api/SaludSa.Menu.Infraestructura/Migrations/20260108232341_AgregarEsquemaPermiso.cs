using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Menu.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEsquemaPermiso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Permiso");

            migrationBuilder.RenameTable(
                name: "Permiso",
                newName: "Permiso",
                newSchema: "Permiso");

            migrationBuilder.RenameTable(
                name: "ComponenteUiPermiso",
                newName: "ComponenteUiPermiso",
                newSchema: "Permiso");

            migrationBuilder.RenameTable(
                name: "ComponentesUI",
                newName: "ComponentesUI",
                newSchema: "Permiso");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Permiso",
                schema: "Permiso",
                newName: "Permiso");

            migrationBuilder.RenameTable(
                name: "ComponenteUiPermiso",
                schema: "Permiso",
                newName: "ComponenteUiPermiso");

            migrationBuilder.RenameTable(
                name: "ComponentesUI",
                schema: "Permiso",
                newName: "ComponentesUI");
        }
    }
}
