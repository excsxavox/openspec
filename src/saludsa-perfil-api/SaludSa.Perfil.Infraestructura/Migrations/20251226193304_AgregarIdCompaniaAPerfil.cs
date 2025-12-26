using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIdCompaniaAPerfil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "IdCompania",
                table: "Perfil",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_IdCompania",
                table: "Perfil",
                column: "IdCompania");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Perfil_IdCompania",
                table: "Perfil");

            migrationBuilder.DropColumn(
                name: "IdCompania",
                table: "Perfil");
        }
    }
}
