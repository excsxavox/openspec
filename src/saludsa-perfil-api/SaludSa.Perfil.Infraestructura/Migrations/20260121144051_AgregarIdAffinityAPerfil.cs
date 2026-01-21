using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIdAffinityAPerfil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                table: "Perfil",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "Perfil");
        }
    }
}
