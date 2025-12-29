using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class RenombrarEmpresaACompaniaYAgregarJerarquiaRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Empresas");

            migrationBuilder.DropColumn(
                name: "IntentosLoginFallidos",
                table: "Usuarios");

            migrationBuilder.CreateTable(
                name: "CompaniaRoles",
                columns: table => new
                {
                    IdCompaniaRol = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRol = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_CompaniaRoles", x => x.IdCompaniaRol);
                });

            migrationBuilder.CreateTable(
                name: "Companias",
                columns: table => new
                {
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoCompania = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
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
                    table.PrimaryKey("PK_Companias", x => x.IdCompania);
                });

            migrationBuilder.CreateTable(
                name: "JerarquiaRoles",
                columns: table => new
                {
                    IdRol = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdRolPadre = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CodigoRol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NombreRol = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RutaRol = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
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
                    table.PrimaryKey("PK_JerarquiaRoles", x => x.IdRol);
                    table.ForeignKey(
                        name: "FK_JerarquiaRoles_JerarquiaRoles_IdRolPadre",
                        column: x => x.IdRolPadre,
                        principalTable: "JerarquiaRoles",
                        principalColumn: "IdRol",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaRoles_Activo",
                table: "CompaniaRoles",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaRoles_IdCompania",
                table: "CompaniaRoles",
                column: "IdCompania");

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaRoles_IdCompania_IdRol",
                table: "CompaniaRoles",
                columns: new[] { "IdCompania", "IdRol" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompaniaRoles_IdRol",
                table: "CompaniaRoles",
                column: "IdRol");

            migrationBuilder.CreateIndex(
                name: "IX_Companias_Activo",
                table: "Companias",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Companias_CodigoCompania",
                table: "Companias",
                column: "CodigoCompania",
                unique: true);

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompaniaRoles");

            migrationBuilder.DropTable(
                name: "Companias");

            migrationBuilder.DropTable(
                name: "JerarquiaRoles");

            migrationBuilder.AddColumn<int>(
                name: "IntentosLoginFallidos",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Empresas",
                columns: table => new
                {
                    IdEmpresa = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CorreoContacto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EsActiva = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Nit = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empresas", x => x.IdEmpresa);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Empresas_EsActiva",
                table: "Empresas",
                column: "EsActiva");

            migrationBuilder.CreateIndex(
                name: "IX_Empresas_Nit",
                table: "Empresas",
                column: "Nit",
                unique: true);
        }
    }
}
