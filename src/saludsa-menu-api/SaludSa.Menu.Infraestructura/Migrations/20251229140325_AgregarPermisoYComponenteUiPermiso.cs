using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Menu.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarPermisoYComponenteUiPermiso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Permiso",
                columns: table => new
                {
                    IdPermiso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoRecurso = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombreRecurso = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CodigoAccion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    API = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_Permiso", x => x.IdPermiso);
                });

            migrationBuilder.CreateTable(
                name: "ComponenteUiPermiso",
                columns: table => new
                {
                    IdComponenteUiPermiso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdComponenteUI = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_ComponenteUiPermiso", x => x.IdComponenteUiPermiso);
                    table.ForeignKey(
                        name: "FK_ComponenteUiPermiso_ComponentesUI_IdComponenteUI",
                        column: x => x.IdComponenteUI,
                        principalTable: "ComponentesUI",
                        principalColumn: "IdComponenteUI",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComponenteUiPermiso_Permiso_IdPermiso",
                        column: x => x.IdPermiso,
                        principalTable: "Permiso",
                        principalColumn: "IdPermiso",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComponenteUiPermiso_Activo",
                table: "ComponenteUiPermiso",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_ComponenteUiPermiso_Componente_Permiso",
                table: "ComponenteUiPermiso",
                columns: new[] { "IdComponenteUI", "IdPermiso" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComponenteUiPermiso_IdComponenteUI",
                table: "ComponenteUiPermiso",
                column: "IdComponenteUI");

            migrationBuilder.CreateIndex(
                name: "IX_ComponenteUiPermiso_IdPermiso",
                table: "ComponenteUiPermiso",
                column: "IdPermiso");

            migrationBuilder.CreateIndex(
                name: "IX_Permiso_Activo",
                table: "Permiso",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Permiso_CodigoRecurso",
                table: "Permiso",
                column: "CodigoRecurso");

            migrationBuilder.CreateIndex(
                name: "IX_Permiso_Recurso_Accion",
                table: "Permiso",
                columns: new[] { "CodigoRecurso", "CodigoAccion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ComponenteUiPermiso");

            migrationBuilder.DropTable(
                name: "Permiso");
        }
    }
}
