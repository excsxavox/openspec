using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Catalogos.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class InicialCatalogos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "CATALOG");

            migrationBuilder.CreateTable(
                name: "MASTER_CATALOGS",
                schema: "CATALOG",
                columns: table => new
                {
                    idMasterCatalog = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    idEnterprise = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    name = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    value = table.Column<string>(type: "nvarchar(max)", maxLength: 2147483647, nullable: false),
                    orderLevel = table.Column<int>(type: "int", nullable: false),
                    isActive = table.Column<bool>(type: "bit", nullable: false),
                    createdAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updateAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    deleteAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MASTER_CATALOGS", x => x.idMasterCatalog);
                });

            migrationBuilder.CreateTable(
                name: "DETAIL_CATALOGS",
                schema: "CATALOG",
                columns: table => new
                {
                    idDetailCatalog = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    idMasterCatalog = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    idEnterprise = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    level = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    value = table.Column<string>(type: "nvarchar(max)", maxLength: 2147483647, nullable: false),
                    orderLevel = table.Column<int>(type: "int", nullable: false),
                    relationOrder = table.Column<int>(type: "int", nullable: false),
                    isActive = table.Column<bool>(type: "bit", nullable: false),
                    createdAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updateAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    deleteAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DETAIL_CATALOGS", x => x.idDetailCatalog);
                    table.ForeignKey(
                        name: "FK_DETAIL_CATALOGS_MASTER_CATALOGS_idMasterCatalog",
                        column: x => x.idMasterCatalog,
                        principalSchema: "CATALOG",
                        principalTable: "MASTER_CATALOGS",
                        principalColumn: "idMasterCatalog",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DetailCatalogs_IdCatalogoMaestro",
                schema: "CATALOG",
                table: "DETAIL_CATALOGS",
                column: "idMasterCatalog");

            migrationBuilder.CreateIndex(
                name: "IX_DetailCatalogs_IdCatalogoMaestro_Nivel",
                schema: "CATALOG",
                table: "DETAIL_CATALOGS",
                columns: new[] { "idMasterCatalog", "level" });

            migrationBuilder.CreateIndex(
                name: "IX_DetailCatalogs_IdEmpresa",
                schema: "CATALOG",
                table: "DETAIL_CATALOGS",
                column: "idEnterprise");

            migrationBuilder.CreateIndex(
                name: "IX_MasterCatalogs_Codigo_IdEmpresa",
                schema: "CATALOG",
                table: "MASTER_CATALOGS",
                columns: new[] { "name", "idEnterprise" });

            migrationBuilder.CreateIndex(
                name: "IX_MasterCatalogs_IdEmpresa",
                schema: "CATALOG",
                table: "MASTER_CATALOGS",
                column: "idEnterprise");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DETAIL_CATALOGS",
                schema: "CATALOG");

            migrationBuilder.DropTable(
                name: "MASTER_CATALOGS",
                schema: "CATALOG");
        }
    }
}
