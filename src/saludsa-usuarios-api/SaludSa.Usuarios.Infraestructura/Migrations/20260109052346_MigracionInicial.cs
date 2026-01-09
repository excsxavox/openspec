using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class MigracionInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Companias",
                columns: table => new
                {
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoCompania = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TipoCompania = table.Column<int>(type: "int", nullable: false),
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
                name: "CompaniaNegocios",
                columns: table => new
                {
                    IdTenant = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompaniaRelacionada = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IdCodigoRol = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoRol = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NombreRol = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                });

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
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                        name: "FK_JerarquiaZonas_CompaniaNegocios_IdTenant",
                        column: x => x.IdCompania,
                        principalTable: "CompaniaNegocios",
                        principalColumn: "IdTenant",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JerarquiaZonas_JerarquiaZonas_IdZonaPadre",
                        column: x => x.IdZonaPadre,
                        principalTable: "JerarquiaZonas",
                        principalColumn: "IdZona",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Documento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TipoIdentificacion = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CodigoIdentificacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NombreUsuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Apellido = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_Usuarios", x => x.IdUsuario);
                    table.ForeignKey(
                        name: "FK_Usuarios_CompaniaNegocios_IdTenant",
                        column: x => x.IdCompania,
                        principalTable: "CompaniaNegocios",
                        principalColumn: "IdTenant",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Lugares",
                columns: table => new
                {
                    IdLugar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdZona = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdLugarPadre = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CodigoLugar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NombreLugar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                        name: "FK_Lugares_CompaniaNegocios_IdTenant",
                        column: x => x.IdCompania,
                        principalTable: "CompaniaNegocios",
                        principalColumn: "IdTenant",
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
                name: "IX_Lugares_Activo",
                table: "Lugares",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Lugares_CodigoLugar",
                table: "Lugares",
                column: "CodigoLugar");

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

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Activo",
                table: "Usuarios",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_IdCompania",
                table: "Usuarios",
                column: "IdCompania");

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
                name: "UsuarioLugares");

            migrationBuilder.DropTable(
                name: "UsuarioZonas");

            migrationBuilder.DropTable(
                name: "Lugares");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "JerarquiaZonas");

            migrationBuilder.DropTable(
                name: "CompaniaNegocios");

            migrationBuilder.DropTable(
                name: "Companias");
        }
    }
}
