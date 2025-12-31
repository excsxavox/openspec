using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class EliminarIndiceUnicoCodigoLugar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lugares_CodigoLugar",
                table: "Lugares");

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_CodigoLugar",
                table: "Lugares",
                column: "CodigoLugar");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lugares_CodigoLugar",
                table: "Lugares");

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_CodigoLugar",
                table: "Lugares",
                column: "CodigoLugar",
                unique: true);
        }
    }
}
