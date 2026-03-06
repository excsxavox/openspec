using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Menu.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarTablaParametrizacionVentana : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParametrizacionVentana",
                columns: table => new
                {
                    IdParametrizacionVentana = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdComponenteUI = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UrlJson = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CodigoConfiguracion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParametrizacionVentana", x => x.IdParametrizacionVentana);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionVentana_Componente_Compania_Codigo",
                table: "ParametrizacionVentana",
                columns: new[] { "IdComponenteUI", "IdCompania", "CodigoConfiguracion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionVentana_IdCompania",
                table: "ParametrizacionVentana",
                column: "IdCompania");

            migrationBuilder.AddForeignKey(
                name: "FK_ParametrizacionVentana_ComponentesUI_IdComponenteUI",
                table: "ParametrizacionVentana",
                column: "IdComponenteUI",
                principalTable: "ComponentesUI",
                principalColumn: "IdComponenteUI",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ParametrizacionVentana_ComponentesUI_IdComponenteUI",
                table: "ParametrizacionVentana");

            migrationBuilder.DropTable(
                name: "ParametrizacionVentana");
        }
    }
}
