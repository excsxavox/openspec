using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Catalogos.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "CATALOGOS");

            migrationBuilder.CreateTable(
                name: "MAESTROS",
                schema: "CATALOGOS",
                columns: table => new
                {
                    IdCatalogoMaestro = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdEmpresa = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Valor = table.Column<string>(type: "nvarchar(max)", maxLength: 2147483647, nullable: false),
                    OrdenNivel = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MAESTROS", x => x.IdCatalogoMaestro);
                });

            migrationBuilder.CreateTable(
                name: "DETALLES",
                schema: "CATALOGOS",
                columns: table => new
                {
                    IdCatalogoDetalle = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatalogoMaestro = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdEmpresa = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nivel = table.Column<int>(type: "int", nullable: false),
                    CodigoDetalle = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Valor = table.Column<string>(type: "nvarchar(max)", maxLength: 2147483647, nullable: false),
                    OrdenNivel = table.Column<int>(type: "int", nullable: false),
                    OrdenRelacion = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DETALLES", x => x.IdCatalogoDetalle);
                    table.ForeignKey(
                        name: "FK_DETALLES_MAESTROS_IdCatalogoMaestro",
                        column: x => x.IdCatalogoMaestro,
                        principalSchema: "CATALOGOS",
                        principalTable: "MAESTROS",
                        principalColumn: "IdCatalogoMaestro",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DetailCatalogs_IdCatalogoMaestro",
                schema: "CATALOGOS",
                table: "DETALLES",
                column: "IdCatalogoMaestro");

            migrationBuilder.CreateIndex(
                name: "IX_DetailCatalogs_IdCatalogoMaestro_Nivel",
                schema: "CATALOGOS",
                table: "DETALLES",
                columns: new[] { "IdCatalogoMaestro", "Nivel" });

            migrationBuilder.CreateIndex(
                name: "IX_DetailCatalogs_IdEmpresa",
                schema: "CATALOGOS",
                table: "DETALLES",
                column: "IdEmpresa");

            migrationBuilder.CreateIndex(
                name: "IX_MasterCatalogs_Codigo_IdEmpresa",
                schema: "CATALOGOS",
                table: "MAESTROS",
                columns: new[] { "Codigo", "IdEmpresa" });

            migrationBuilder.CreateIndex(
                name: "IX_MasterCatalogs_IdEmpresa",
                schema: "CATALOGOS",
                table: "MAESTROS",
                column: "IdEmpresa");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DETALLES",
                schema: "CATALOGOS");

            migrationBuilder.DropTable(
                name: "MAESTROS",
                schema: "CATALOGOS");
        }
    }
}
