using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class EliminarTablaPerfilPermisos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PerfilPermisos");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PerfilPermisos",
                columns: table => new
                {
                    IdPerfilPermiso = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdPerfil = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdPermiso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Permitido = table.Column<bool>(type: "bit", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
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
                });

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
        }
    }
}
