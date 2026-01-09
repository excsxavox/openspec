using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEsquemaPerfil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Perfil");

            migrationBuilder.RenameTable(
                name: "PerfilUsuario",
                newName: "PerfilUsuario",
                newSchema: "Perfil");

            migrationBuilder.RenameTable(
                name: "PerfilPermisos",
                newName: "PerfilPermisos",
                newSchema: "Perfil");

            migrationBuilder.RenameTable(
                name: "PerfilComponentesUI",
                newName: "PerfilComponentesUI",
                newSchema: "Perfil");

            migrationBuilder.RenameTable(
                name: "Perfil",
                newName: "Perfil",
                newSchema: "Perfil");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "PerfilUsuario",
                schema: "Perfil",
                newName: "PerfilUsuario");

            migrationBuilder.RenameTable(
                name: "PerfilPermisos",
                schema: "Perfil",
                newName: "PerfilPermisos");

            migrationBuilder.RenameTable(
                name: "PerfilComponentesUI",
                schema: "Perfil",
                newName: "PerfilComponentesUI");

            migrationBuilder.RenameTable(
                name: "Perfil",
                schema: "Perfil",
                newName: "Perfil");
        }
    }
}
