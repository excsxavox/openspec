using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class MigrarCompaniaRolACompaniaNegocio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JerarquiaZonas_Companias_IdCompania",
                table: "JerarquiaZonas");

            migrationBuilder.DropForeignKey(
                name: "FK_Lugares_Companias_IdCompania",
                table: "Lugares");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_HashCorreo",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "HashCorreo",
                table: "Usuarios");

            migrationBuilder.AddColumn<Guid>(
                name: "IdAffinity",
                table: "Usuarios",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdAffinity",
                table: "Lugares",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdAffinity",
                table: "JerarquiaZonas",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CompaniaNegocios",
                columns: table => new
                {
                    IdTenant = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompaniaRelacionada = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IdCodigoRol = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoRol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NombreRol = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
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
                    table.PrimaryKey("PK_CompaniaNegocios", x => x.IdTenant);
                    table.ForeignKey(
                        name: "FK_CompaniaNegocios_Companias_IdCompania",
                        column: x => x.IdCompania,
                        principalTable: "Companias",
                        principalColumn: "IdCompania",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompaniaNegocios_Companias_IdCompaniaRelacionada",
                        column: x => x.IdCompaniaRelacionada,
                        principalTable: "Companias",
                        principalColumn: "IdCompania",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompaniaNegocios_JerarquiaRoles_IdCodigoRol",
                        column: x => x.IdCodigoRol,
                        principalTable: "JerarquiaRoles",
                        principalColumn: "IdRol",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaNegocios_Activo",
                table: "CompaniaNegocios",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaNegocios_IdCodigoRol",
                table: "CompaniaNegocios",
                column: "IdCodigoRol");

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaNegocios_IdCompania",
                table: "CompaniaNegocios",
                column: "IdCompania");

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaNegocios_IdCompania_IdCodigoRol_Unique",
                table: "CompaniaNegocios",
                columns: new[] { "IdCompania", "IdCodigoRol" },
                unique: true,
                filter: "[IdCompaniaRelacionada] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaNegocios_IdCompania_IdCompaniaRelacionada_IdCodigoRol_Unique",
                table: "CompaniaNegocios",
                columns: new[] { "IdCompania", "IdCompaniaRelacionada", "IdCodigoRol" },
                unique: true,
                filter: "[IdCompaniaRelacionada] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaNegocios_IdCompaniaRelacionada",
                table: "CompaniaNegocios",
                column: "IdCompaniaRelacionada");

            migrationBuilder.AddForeignKey(
                name: "FK_JerarquiaRoles_CompaniaNegocios_IdTenant",
                table: "JerarquiaRoles",
                column: "IdCompania",
                principalTable: "CompaniaNegocios",
                principalColumn: "IdTenant",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JerarquiaZonas_CompaniaNegocios_IdTenant",
                table: "JerarquiaZonas",
                column: "IdCompania",
                principalTable: "CompaniaNegocios",
                principalColumn: "IdTenant",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Lugares_CompaniaNegocios_IdTenant",
                table: "Lugares",
                column: "IdCompania",
                principalTable: "CompaniaNegocios",
                principalColumn: "IdTenant",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_CompaniaNegocios_IdTenant",
                table: "Usuarios",
                column: "IdCompania",
                principalTable: "CompaniaNegocios",
                principalColumn: "IdTenant",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JerarquiaRoles_CompaniaNegocios_IdTenant",
                table: "JerarquiaRoles");

            migrationBuilder.DropForeignKey(
                name: "FK_JerarquiaZonas_CompaniaNegocios_IdTenant",
                table: "JerarquiaZonas");

            migrationBuilder.DropForeignKey(
                name: "FK_Lugares_CompaniaNegocios_IdTenant",
                table: "Lugares");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_CompaniaNegocios_IdTenant",
                table: "Usuarios");

            migrationBuilder.DropTable(
                name: "CompaniaNegocios");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "Lugares");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                table: "JerarquiaZonas");

            migrationBuilder.AddColumn<string>(
                name: "HashCorreo",
                table: "Usuarios",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_HashCorreo",
                table: "Usuarios",
                column: "HashCorreo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_JerarquiaZonas_Companias_IdCompania",
                table: "JerarquiaZonas",
                column: "IdCompania",
                principalTable: "Companias",
                principalColumn: "IdCompania",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Lugares_Companias_IdCompania",
                table: "Lugares",
                column: "IdCompania",
                principalTable: "Companias",
                principalColumn: "IdCompania",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
