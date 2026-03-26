using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIdCompaniaAPerfil : Migration
    {
        private const string NombreTablaPerfil = "Perfil";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "IdCompania",
                table: NombreTablaPerfil,
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_IdCompania",
                table: NombreTablaPerfil,
                column: "IdCompania");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Perfil_IdCompania",
                table: NombreTablaPerfil);

            migrationBuilder.DropColumn(
                name: "IdCompania",
                table: NombreTablaPerfil);
        }
    }
}
