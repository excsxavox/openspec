using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class CambiarIdCompaniaRelacionadaAIdTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar la Foreign Key antigua que referencia a Companias
            migrationBuilder.DropForeignKey(
                name: "FK_CompaniaNegocios_Companias_IdCompaniaRelacionada",
                table: "CompaniaNegocios");

            // Crear la nueva Foreign Key que referencia a IdTenant de CompaniaNegocios (self-reference)
            migrationBuilder.AddForeignKey(
                name: "FK_CompaniaNegocios_CompaniaNegocios_IdCompaniaRelacionada",
                table: "CompaniaNegocios",
                column: "IdCompaniaRelacionada",
                principalTable: "CompaniaNegocios",
                principalColumn: "IdTenant",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revertir: eliminar la nueva FK
            migrationBuilder.DropForeignKey(
                name: "FK_CompaniaNegocios_CompaniaNegocios_IdCompaniaRelacionada",
                table: "CompaniaNegocios");

            // Revertir: recrear la FK antigua que referencia a Companias
            migrationBuilder.AddForeignKey(
                name: "FK_CompaniaNegocios_Companias_IdCompaniaRelacionada",
                table: "CompaniaNegocios",
                column: "IdCompaniaRelacionada",
                principalTable: "Companias",
                principalColumn: "IdCompania",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
