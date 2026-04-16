using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class IncentivoParametroIncentivoRelacionIdNuevasColumnas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IncentivoParametroIncentivo",
                schema: "Incentivos",
                columns: table => new
                {
                    IdIncentivo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdIncentivoParametros = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncentivoParametroIncentivo", x => new { x.IdIncentivo, x.IdIncentivoParametros });
                    table.ForeignKey(
                        name: "FK_IncentivoParametroIncentivo_IncentivoParametros_IdIncentivoParametros",
                        column: x => x.IdIncentivoParametros,
                        principalSchema: "Incentivos",
                        principalTable: "IncentivoParametros",
                        principalColumn: "IdIncentivoParametros",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IncentivoParametroIncentivo_Incentivo_IdIncentivo",
                        column: x => x.IdIncentivo,
                        principalSchema: "Incentivos",
                        principalTable: "Incentivo",
                        principalColumn: "IdIncentivo",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IncentivoParametroIncentivo_IdIncentivoParametros",
                schema: "Incentivos",
                table: "IncentivoParametroIncentivo",
                column: "IdIncentivoParametros");

            migrationBuilder.Sql("""
                INSERT INTO [Incentivos].[IncentivoParametroIncentivo] ([IdIncentivo], [IdIncentivoParametros])
                SELECT [IdIncentivo], [IdIncentivoParametros]
                FROM [Incentivos].[IncentivoParametros];
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_IncentivoParametros_Incentivo_IdIncentivo",
                schema: "Incentivos",
                table: "IncentivoParametros");

            migrationBuilder.DropIndex(
                name: "IX_IncentivoParametros_IdIncentivo",
                schema: "Incentivos",
                table: "IncentivoParametros");

            migrationBuilder.DropColumn(
                name: "IdIncentivo",
                schema: "Incentivos",
                table: "IncentivoParametros");

            migrationBuilder.AddColumn<string>(
                name: "RelacionIdMigracion",
                schema: "Incentivos",
                table: "IncentivoParametros",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE [Incentivos].[IncentivoParametros]
                SET [RelacionIdMigracion] = CONVERT(varchar(36), [RelacionId])
                WHERE [RelacionId] IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "RelacionId",
                schema: "Incentivos",
                table: "IncentivoParametros");

            migrationBuilder.RenameColumn(
                name: "RelacionIdMigracion",
                schema: "Incentivos",
                table: "IncentivoParametros",
                newName: "RelacionId");

            migrationBuilder.AddColumn<string>(
                name: "CodigoPerfil",
                schema: "Incentivos",
                table: "IncentivoParametros",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdCompania",
                schema: "Incentivos",
                table: "IncentivoParametros",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdPerfil",
                schema: "Incentivos",
                table: "IncentivoParametros",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ValorMaximo",
                schema: "Incentivos",
                table: "IncentivoParametros",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ValorMinimo",
                schema: "Incentivos",
                table: "IncentivoParametros",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new InvalidOperationException(
                "La reversión automática de IncentivoParametroIncentivoRelacionIdNuevasColumnas no está soportada: " +
                "pérdida de vínculos N:N y de RelacionId como texto. Restaurar desde copia de seguridad o script manual.");
        }
    }
}
