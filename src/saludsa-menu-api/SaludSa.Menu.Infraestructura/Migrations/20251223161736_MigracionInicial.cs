using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Menu.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class MigracionInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ComponentesUI",
                columns: table => new
                {
                    IdComponenteUI = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdComponentePadre = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CodigoComponente = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NombreComponente = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Ruta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Icono = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    EsVisible = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentesUI", x => x.IdComponenteUI);
                    table.ForeignKey(
                        name: "FK_ComponentesUI_ComponentesUI_IdComponentePadre",
                        column: x => x.IdComponentePadre,
                        principalTable: "ComponentesUI",
                        principalColumn: "IdComponenteUI",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesUI_Activo",
                table: "ComponentesUI",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesUI_CodigoComponente",
                table: "ComponentesUI",
                column: "CodigoComponente",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesUI_EsVisible",
                table: "ComponentesUI",
                column: "EsVisible");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesUI_IdComponentePadre",
                table: "ComponentesUI",
                column: "IdComponentePadre");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesUI_Orden",
                table: "ComponentesUI",
                column: "Orden");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ComponentesUI");
        }
    }
}
