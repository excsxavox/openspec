using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Perfil.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarDescripcionPerfilYEsVisible : Migration
    {
        private const string NombreTablaPermisos = "Permisos";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PerfilPermisos_Permisos_IdPermiso",
                table: "PerfilPermisos");

            migrationBuilder.DropTable(
                name: NombreTablaPermisos);

            migrationBuilder.DropColumn(
                name: "AccionesPermitidas",
                table: "PerfilComponentesUI");

            migrationBuilder.AddColumn<bool>(
                name: "EsVisible",
                table: "PerfilComponentesUI",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "DescripcionPerfil",
                table: "Perfil",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EsVisible",
                table: "PerfilComponentesUI");

            migrationBuilder.DropColumn(
                name: "DescripcionPerfil",
                table: "Perfil");

            migrationBuilder.AddColumn<string>(
                name: "AccionesPermitidas",
                table: "PerfilComponentesUI",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: NombreTablaPermisos,
                columns: table => new
                {
                    IdPermiso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    CodigoAccion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CodigoRecurso = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DescripcionPermiso = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NombreAccion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NombreRecurso = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permisos", x => x.IdPermiso);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Permisos_Activo",
                table: NombreTablaPermisos,
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_Permisos_CodigoRecurso",
                table: NombreTablaPermisos,
                column: "CodigoRecurso");

            migrationBuilder.CreateIndex(
                name: "IX_Permisos_Recurso_Accion",
                table: NombreTablaPermisos,
                columns: new[] { "CodigoRecurso", "CodigoAccion" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PerfilPermisos_Permisos_IdPermiso",
                table: "PerfilPermisos",
                column: "IdPermiso",
                principalTable: NombreTablaPermisos,
                principalColumn: "IdPermiso",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
