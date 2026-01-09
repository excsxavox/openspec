using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class EliminarJerarquiaRol : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CompaniaNegocios_JerarquiaRoles_IdCodigoRol",
                table: "CompaniaNegocios");

            migrationBuilder.DropTable(
                name: "JerarquiaRoles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JerarquiaRoles",
                columns: table => new
                {
                    IdRol = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CodigoRol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdRolPadre = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Nivel = table.Column<int>(type: "int", nullable: false),
                    NombreRol = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RutaRol = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JerarquiaRoles", x => x.IdRol);
                    table.ForeignKey(
                        name: "FK_JerarquiaRoles_CompaniaNegocios_IdTenant",
                        column: x => x.IdCompania,
                        principalTable: "CompaniaNegocios",
                        principalColumn: "IdTenant",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JerarquiaRoles_JerarquiaRoles_IdRolPadre",
                        column: x => x.IdRolPadre,
                        principalTable: "JerarquiaRoles",
                        principalColumn: "IdRol",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaRoles_Activo",
                table: "JerarquiaRoles",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaRoles_CodigoRol",
                table: "JerarquiaRoles",
                column: "CodigoRol",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaRoles_IdCompania",
                table: "JerarquiaRoles",
                column: "IdCompania");

            migrationBuilder.CreateIndex(
                name: "IX_JerarquiaRoles_IdRolPadre",
                table: "JerarquiaRoles",
                column: "IdRolPadre");

            migrationBuilder.AddForeignKey(
                name: "FK_CompaniaNegocios_JerarquiaRoles_IdCodigoRol",
                table: "CompaniaNegocios",
                column: "IdCodigoRol",
                principalTable: "JerarquiaRoles",
                principalColumn: "IdRol",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
