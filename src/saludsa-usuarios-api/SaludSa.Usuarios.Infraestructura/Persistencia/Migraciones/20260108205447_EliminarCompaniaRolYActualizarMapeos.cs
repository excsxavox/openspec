using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class EliminarCompaniaRolYActualizarMapeos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompaniaRoles");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompaniaRoles",
                columns: table => new
                {
                    IdCompaniaRol = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdRol = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompaniaRoles", x => x.IdCompaniaRol);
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
        }
    }
}
