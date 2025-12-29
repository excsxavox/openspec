using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarTipoCompania : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TipoCompania",
                table: "Companias",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "JerarquiaZonas",
                columns: table => new
                {
                    IdZona = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdZonaPadre = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TipoZona = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NombreZona = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RutaZona = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Nivel = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JerarquiaZonas", x => x.IdZona);
                    table.ForeignKey(
                        name: "FK_JerarquiaZonas_JerarquiaZonas_IdZonaPadre",
                        column: x => x.IdZonaPadre,
                        principalTable: "JerarquiaZonas",
                        principalColumn: "IdZona",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioZonas",
                columns: table => new
                {
                    IdUsuarioZona = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdZona = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_UsuarioZonas", x => x.IdUsuarioZona);
                    table.ForeignKey(
                        name: "FK_UsuarioZonas_JerarquiaZonas_IdZona",
                        column: x => x.IdZona,
                        principalTable: "JerarquiaZonas",
                        principalColumn: "IdZona",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioZonas_Usuarios_IdUsuario",
                        column: x => x.IdUsuario,
                        principalTable: "Usuarios",
                        principalColumn: "IdUsuario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaZonas_Activo",
                table: "JerarquiaZonas",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaZonas_IdCompania",
                table: "JerarquiaZonas",
                column: "IdCompania");

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaZonas_IdZonaPadre",
                table: "JerarquiaZonas",
                column: "IdZonaPadre");

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaZonas_RutaZona",
                table: "JerarquiaZonas",
                column: "RutaZona");

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaZonas_TipoZona",
                table: "JerarquiaZonas",
                column: "TipoZona");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioZonas_Activo",
                table: "UsuarioZonas",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioZonas_IdUsuario",
                table: "UsuarioZonas",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioZonas_IdUsuario_IdZona",
                table: "UsuarioZonas",
                columns: new[] { "IdUsuario", "IdZona" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioZonas_IdZona",
                table: "UsuarioZonas",
                column: "IdZona");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsuarioZonas");

            migrationBuilder.DropTable(
                name: "JerarquiaZonas");

            migrationBuilder.DropColumn(
                name: "TipoCompania",
                table: "Companias");
        }
    }
}
