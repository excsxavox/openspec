using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Catalogos.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class MigracionCatalogoEntidadAuditable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DETALLES_MAESTROS_IdCatalogoMaestro",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.DropTable(
                name: "MAESTROS",
                schema: "CATALOGOS");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DETALLES",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.DropIndex(
                name: "IX_DetailCatalogs_IdCatalogoMaestro",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.DropIndex(
                name: "IX_DetailCatalogs_IdCatalogoMaestro_Nivel",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.DropColumn(
                name: "IdCatalogoDetalle",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.DropColumn(
                name: "CodigoDetalle",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.DropColumn(
                name: "Nivel",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.DropColumn(
                name: "OrdenNivel",
                schema: "CATALOGOS",
                table: "DETALLES");

            migrationBuilder.EnsureSchema(
                name: "Sistema");

            migrationBuilder.RenameTable(
                name: "DETALLES",
                schema: "CATALOGOS",
                newName: "CatalogoDetalles",
                newSchema: "Sistema");

            migrationBuilder.RenameColumn(
                name: "OrdenRelacion",
                schema: "Sistema",
                table: "CatalogoDetalles",
                newName: "Orden");

            migrationBuilder.RenameColumn(
                name: "IdEmpresa",
                schema: "Sistema",
                table: "CatalogoDetalles",
                newName: "IdCatalogos");

            migrationBuilder.RenameColumn(
                name: "IdCatalogoMaestro",
                schema: "Sistema",
                table: "CatalogoDetalles",
                newName: "IdCatalogoDetalles");

            migrationBuilder.RenameColumn(
                name: "FechaActualizacion",
                schema: "Sistema",
                table: "CatalogoDetalles",
                newName: "FechaModificacion");

            migrationBuilder.RenameIndex(
                name: "IX_DetailCatalogs_IdEmpresa",
                schema: "Sistema",
                table: "CatalogoDetalles",
                newName: "IX_CatalogoDetalles_IdCatalogos");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaEliminacion",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<string>(
                name: "Codigo",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "IdCatalogoDetallePadre",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsuarioCreacion",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UsuarioEliminacion",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsuarioModificacion",
                schema: "Sistema",
                table: "CatalogoDetalles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CatalogoDetalles",
                schema: "Sistema",
                table: "CatalogoDetalles",
                column: "IdCatalogoDetalles");

            migrationBuilder.CreateTable(
                name: "Catalogo",
                schema: "Sistema",
                columns: table => new
                {
                    IdCatalogos = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompanias = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Valor = table.Column<string>(type: "nvarchar(max)", maxLength: 2147483647, nullable: false),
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
                    table.PrimaryKey("PK_Catalogo", x => x.IdCatalogos);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoDetalles_IdPadre",
                schema: "Sistema",
                table: "CatalogoDetalles",
                column: "IdCatalogoDetallePadre");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoDetalles_Orden",
                schema: "Sistema",
                table: "CatalogoDetalles",
                column: "Orden");

            migrationBuilder.CreateIndex(
                name: "IX_Catalogo_IdCompania",
                schema: "Sistema",
                table: "Catalogo",
                column: "IdCompanias");

            migrationBuilder.CreateIndex(
                name: "UK_Catalogo_Codigo",
                schema: "Sistema",
                table: "Catalogo",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CatalogoDetalles_CatalogoDetalles_IdCatalogoDetallePadre",
                schema: "Sistema",
                table: "CatalogoDetalles",
                column: "IdCatalogoDetallePadre",
                principalSchema: "Sistema",
                principalTable: "CatalogoDetalles",
                principalColumn: "IdCatalogoDetalles",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CatalogoDetalles_Catalogo_IdCatalogos",
                schema: "Sistema",
                table: "CatalogoDetalles",
                column: "IdCatalogos",
                principalSchema: "Sistema",
                principalTable: "Catalogo",
                principalColumn: "IdCatalogos",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CatalogoDetalles_CatalogoDetalles_IdCatalogoDetallePadre",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropForeignKey(
                name: "FK_CatalogoDetalles_Catalogo_IdCatalogos",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropTable(
                name: "Catalogo",
                schema: "Sistema");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CatalogoDetalles",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropIndex(
                name: "IX_CatalogoDetalles_IdPadre",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropIndex(
                name: "IX_CatalogoDetalles_Orden",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropColumn(
                name: "Codigo",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropColumn(
                name: "IdCatalogoDetallePadre",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropColumn(
                name: "UsuarioCreacion",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropColumn(
                name: "UsuarioEliminacion",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.DropColumn(
                name: "UsuarioModificacion",
                schema: "Sistema",
                table: "CatalogoDetalles");

            migrationBuilder.EnsureSchema(
                name: "CATALOGOS");

            migrationBuilder.RenameTable(
                name: "CatalogoDetalles",
                schema: "Sistema",
                newName: "DETALLES",
                newSchema: "CATALOGOS");

            migrationBuilder.RenameColumn(
                name: "Orden",
                schema: "CATALOGOS",
                table: "DETALLES",
                newName: "OrdenRelacion");

            migrationBuilder.RenameColumn(
                name: "IdCatalogos",
                schema: "CATALOGOS",
                table: "DETALLES",
                newName: "IdEmpresa");

            migrationBuilder.RenameColumn(
                name: "FechaModificacion",
                schema: "CATALOGOS",
                table: "DETALLES",
                newName: "FechaActualizacion");

            migrationBuilder.RenameColumn(
                name: "IdCatalogoDetalles",
                schema: "CATALOGOS",
                table: "DETALLES",
                newName: "IdCatalogoMaestro");

            migrationBuilder.RenameIndex(
                name: "IX_CatalogoDetalles_IdCatalogos",
                schema: "CATALOGOS",
                table: "DETALLES",
                newName: "IX_DetailCatalogs_IdEmpresa");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaEliminacion",
                schema: "CATALOGOS",
                table: "DETALLES",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdCatalogoDetalle",
                schema: "CATALOGOS",
                table: "DETALLES",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "CodigoDetalle",
                schema: "CATALOGOS",
                table: "DETALLES",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Nivel",
                schema: "CATALOGOS",
                table: "DETALLES",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OrdenNivel",
                schema: "CATALOGOS",
                table: "DETALLES",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddPrimaryKey(
                name: "PK_DETALLES",
                schema: "CATALOGOS",
                table: "DETALLES",
                column: "IdCatalogoDetalle");

            migrationBuilder.CreateTable(
                name: "MAESTROS",
                schema: "CATALOGOS",
                columns: table => new
                {
                    IdCatalogoMaestro = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdEmpresa = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrdenNivel = table.Column<int>(type: "int", nullable: false),
                    Valor = table.Column<string>(type: "nvarchar(max)", maxLength: 2147483647, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MAESTROS", x => x.IdCatalogoMaestro);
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
                name: "IX_MasterCatalogs_Codigo_IdEmpresa",
                schema: "CATALOGOS",
                table: "MAESTROS",
                columns: new[] { "Codigo", "IdEmpresa" });

            migrationBuilder.CreateIndex(
                name: "IX_MasterCatalogs_IdEmpresa",
                schema: "CATALOGOS",
                table: "MAESTROS",
                column: "IdEmpresa");

            migrationBuilder.AddForeignKey(
                name: "FK_DETALLES_MAESTROS_IdCatalogoMaestro",
                schema: "CATALOGOS",
                table: "DETALLES",
                column: "IdCatalogoMaestro",
                principalSchema: "CATALOGOS",
                principalTable: "MAESTROS",
                principalColumn: "IdCatalogoMaestro",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
