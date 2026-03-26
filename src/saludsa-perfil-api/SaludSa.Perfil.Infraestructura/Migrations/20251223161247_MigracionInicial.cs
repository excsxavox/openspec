using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class MigracionInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Perfil",
                columns: table => new
                {
                    IdPerfil = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoPerfil = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombrePerfil = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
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
                    table.PrimaryKey("PK_Perfil", x => x.IdPerfil);
                });

            migrationBuilder.CreateTable(
                name: "Permisos",
                columns: table => new
                {
                    IdPermiso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoRecurso = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombreRecurso = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CodigoAccion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombreAccion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DescripcionPermiso = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_Permisos", x => x.IdPermiso);
                });

            migrationBuilder.CreateTable(
                name: "PerfilComponentesUI",
                columns: table => new
                {
                    IdPerfilComponente = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdPerfil = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdComponenteUI = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccionesPermitidas = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_PerfilComponentesUI", x => x.IdPerfilComponente);
                    table.ForeignKey(
                        name: "FK_PerfilComponentesUI_Perfil_IdPerfil",
                        column: x => x.IdPerfil,
                        principalTable: "Perfil",
                        principalColumn: "IdPerfil",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PerfilUsuario",
                columns: table => new
                {
                    IdUsuarioPerfil = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdPerfil = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaAsignacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VigenteDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VigenteHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_PerfilUsuario", x => x.IdUsuarioPerfil);
                    table.ForeignKey(
                        name: "FK_PerfilUsuario_Perfil_IdPerfil",
                        column: x => x.IdPerfil,
                        principalTable: "Perfil",
                        principalColumn: "IdPerfil",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PerfilPermisos",
                columns: table => new
                {
                    IdPerfilPermiso = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPerfil = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdPermiso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Permitido = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_PerfilPermisos", x => x.IdPerfilPermiso);
                    table.ForeignKey(
                        name: "FK_PerfilPermisos_Perfil_IdPerfil",
                        column: x => x.IdPerfil,
                        principalTable: "Perfil",
                        principalColumn: "IdPerfil",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PerfilPermisos_Permisos_IdPermiso",
                        column: x => x.IdPermiso,
                        principalTable: "Permisos",
                        principalColumn: "IdPermiso",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_Activo",
                table: "Perfil",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Perfil_CodigoPerfil",
                table: "Perfil",
                column: "CodigoPerfil",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilComponentesUI_Activo",
                table: "PerfilComponentesUI",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilComponentesUI_IdComponenteUI",
                table: "PerfilComponentesUI",
                column: "IdComponenteUI");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilComponentesUI_IdPerfil",
                table: "PerfilComponentesUI",
                column: "IdPerfil");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilComponentesUI_Perfil_Componente",
                table: "PerfilComponentesUI",
                columns: new[] { "IdPerfil", "IdComponenteUI" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilPermisos_Activo",
                table: "PerfilPermisos",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilPermisos_IdPerfil",
                table: "PerfilPermisos",
                column: "IdPerfil");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilPermisos_IdPermiso",
                table: "PerfilPermisos",
                column: "IdPermiso");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilPermisos_Perfil_Permiso",
                table: "PerfilPermisos",
                columns: new[] { "IdPerfil", "IdPermiso" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPerfil_IdCompania",
                table: "PerfilUsuario",
                column: "IdCompania");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPerfil_IdPerfil",
                table: "PerfilUsuario",
                column: "IdPerfil");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPerfil_IdUsuario",
                table: "PerfilUsuario",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPerfil_Usuario_Activo",
                table: "PerfilUsuario",
                columns: new[] { "IdUsuario", "Activo" });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioPerfil_Vigencia",
                table: "PerfilUsuario",
                columns: new[] { "VigenteDesde", "VigenteHasta" });

            migrationBuilder.CreateIndex(
                name: "IX_Permisos_Activo",
                table: "Permisos",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Permisos_CodigoRecurso",
                table: "Permisos",
                column: "CodigoRecurso");

            migrationBuilder.CreateIndex(
                name: "IX_Permisos_Recurso_Accion",
                table: "Permisos",
                columns: new[] { "CodigoRecurso", "CodigoAccion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PerfilComponentesUI");

            migrationBuilder.DropTable(
                name: "PerfilPermisos");

            migrationBuilder.DropTable(
                name: "PerfilUsuario");

            migrationBuilder.DropTable(
                name: "Permisos");

            migrationBuilder.DropTable(
                name: "Perfil");
        }
    }
}
