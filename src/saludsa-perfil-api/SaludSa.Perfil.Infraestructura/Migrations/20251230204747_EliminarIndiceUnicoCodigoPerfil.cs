using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class EliminarIndiceUnicoCodigoPerfil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Perfil_CodigoPerfil",
                table: "Perfil");

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_CodigoPerfil",
                table: "Perfil",
                column: "CodigoPerfil");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Perfil_CodigoPerfil",
                table: "Perfil");

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_CodigoPerfil",
                table: "Perfil",
                column: "CodigoPerfil",
                unique: true);
        }
    }
}
