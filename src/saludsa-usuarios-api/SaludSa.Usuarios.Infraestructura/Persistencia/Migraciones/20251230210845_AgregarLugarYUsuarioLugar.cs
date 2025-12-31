using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class AgregarLugarYUsuarioLugar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Lugares",
                columns: table => new
                {
                    IdLugar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdZona = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdLugarPadre = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CodigoLugar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NombreLugar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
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
                    table.PrimaryKey("PK_Lugares", x => x.IdLugar);
                    table.ForeignKey(
                        name: "FK_Lugares_Companias_IdCompania",
                        column: x => x.IdCompania,
                        principalTable: "Companias",
                        principalColumn: "IdCompania",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lugares_JerarquiaZonas_IdZona",
                        column: x => x.IdZona,
                        principalTable: "JerarquiaZonas",
                        principalColumn: "IdZona",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lugares_Lugares_IdLugarPadre",
                        column: x => x.IdLugarPadre,
                        principalTable: "Lugares",
                        principalColumn: "IdLugar",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioLugares",
                columns: table => new
                {
                    IdUsuarioLugar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdLugar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_UsuarioLugares", x => x.IdUsuarioLugar);
                    table.ForeignKey(
                        name: "FK_UsuarioLugares_Lugares_IdLugar",
                        column: x => x.IdLugar,
                        principalTable: "Lugares",
                        principalColumn: "IdLugar",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioLugares_Usuarios_IdUsuario",
                        column: x => x.IdUsuario,
                        principalTable: "Usuarios",
                        principalColumn: "IdUsuario",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_Activo",
                table: "Lugares",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_CodigoLugar",
                table: "Lugares",
                column: "CodigoLugar",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_IdCompania",
                table: "Lugares",
                column: "IdCompania");

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_IdLugarPadre",
                table: "Lugares",
                column: "IdLugarPadre");

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_IdZona",
                table: "Lugares",
                column: "IdZona");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLugares_Activo",
                table: "UsuarioLugares",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLugares_IdLugar",
                table: "UsuarioLugares",
                column: "IdLugar");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLugares_IdUsuario",
                table: "UsuarioLugares",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLugares_IdUsuario_IdLugar",
                table: "UsuarioLugares",
                columns: new[] { "IdUsuario", "IdLugar" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_JerarquiaZonas_Companias_IdCompania",
                table: "JerarquiaZonas",
                column: "IdCompania",
                principalTable: "Companias",
                principalColumn: "IdCompania",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JerarquiaZonas_Companias_IdCompania",
                table: "JerarquiaZonas");

            migrationBuilder.DropTable(
                name: "UsuarioLugares");

            migrationBuilder.DropTable(
                name: "Lugares");
        }
    }
}
