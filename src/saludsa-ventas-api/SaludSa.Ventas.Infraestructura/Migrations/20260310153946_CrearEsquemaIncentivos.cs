using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class CrearEsquemaIncentivos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar tablas del esquema Incentivos si existen (p. ej. esquema anterior con int/IdTipoIncentivo)
            migrationBuilder.Sql("""
                IF OBJECT_ID('[Incentivos].[ApiReglaEntrada]',   'U') IS NOT NULL DROP TABLE [Incentivos].[ApiReglaEntrada];
                IF OBJECT_ID('[Incentivos].[IncentivoApiRegla]', 'U') IS NOT NULL DROP TABLE [Incentivos].[IncentivoApiRegla];
                IF OBJECT_ID('[Incentivos].[IncentivoParametros]','U') IS NOT NULL DROP TABLE [Incentivos].[IncentivoParametros];
                IF OBJECT_ID('[Incentivos].[Regla]',             'U') IS NOT NULL DROP TABLE [Incentivos].[Regla];
                IF OBJECT_ID('[Incentivos].[Incentivo]',         'U') IS NOT NULL DROP TABLE [Incentivos].[Incentivo];
                IF OBJECT_ID('[Incentivos].[Api]',               'U') IS NOT NULL DROP TABLE [Incentivos].[Api];
                DELETE FROM [dbo].[__EFMigrationsHistory] WHERE [MigrationId] = '20260310131910_CrearEsquemaIncentivoConGuids';
                """);

            migrationBuilder.EnsureSchema(
                name: "Incentivos");

            migrationBuilder.CreateTable(
                name: "Api",
                schema: "Incentivos",
                columns: table => new
                {
                    IdApi = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ruta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ParametrosEntrada = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ParametrosSalida = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Api", x => x.IdApi);
                });

            migrationBuilder.CreateTable(
                name: "Incentivo",
                schema: "Incentivos",
                columns: table => new
                {
                    IdIncentivo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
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
                    table.PrimaryKey("PK_Incentivo", x => x.IdIncentivo);
                });

            migrationBuilder.CreateTable(
                name: "Regla",
                schema: "Incentivos",
                columns: table => new
                {
                    IdRegla = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParametrosEntrada = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ParametrosSalida = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Regla", x => x.IdRegla);
                });

            migrationBuilder.CreateTable(
                name: "IncentivoParametros",
                schema: "Incentivos",
                columns: table => new
                {
                    IdIncentivoParametros = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdIncentivo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Valor = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Parametro = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TipoParametro = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CalculoExtra = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    RelacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncentivoParametros", x => x.IdIncentivoParametros);
                    table.ForeignKey(
                        name: "FK_IncentivoParametros_Incentivo_IdIncentivo",
                        column: x => x.IdIncentivo,
                        principalSchema: "Incentivos",
                        principalTable: "Incentivo",
                        principalColumn: "IdIncentivo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncentivoApiRegla",
                schema: "Incentivos",
                columns: table => new
                {
                    IdIncentivoApiRegla = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdIncentivo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdApi = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdRegla = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncentivoApiRegla", x => x.IdIncentivoApiRegla);
                    table.ForeignKey(
                        name: "FK_IncentivoApiRegla_Api_IdApi",
                        column: x => x.IdApi,
                        principalSchema: "Incentivos",
                        principalTable: "Api",
                        principalColumn: "IdApi",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IncentivoApiRegla_Incentivo_IdIncentivo",
                        column: x => x.IdIncentivo,
                        principalSchema: "Incentivos",
                        principalTable: "Incentivo",
                        principalColumn: "IdIncentivo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IncentivoApiRegla_Regla_IdRegla",
                        column: x => x.IdRegla,
                        principalSchema: "Incentivos",
                        principalTable: "Regla",
                        principalColumn: "IdRegla",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ApiReglaEntrada",
                schema: "Incentivos",
                columns: table => new
                {
                    IdApiReglaEntrada = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdIncentivoApiRegla = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParametroApi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ParametroRegla = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiReglaEntrada", x => x.IdApiReglaEntrada);
                    table.ForeignKey(
                        name: "FK_ApiReglaEntrada_IncentivoApiRegla_IdIncentivoApiRegla",
                        column: x => x.IdIncentivoApiRegla,
                        principalSchema: "Incentivos",
                        principalTable: "IncentivoApiRegla",
                        principalColumn: "IdIncentivoApiRegla",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiReglaEntrada_IdIncentivoApiRegla",
                schema: "Incentivos",
                table: "ApiReglaEntrada",
                column: "IdIncentivoApiRegla");

            migrationBuilder.CreateIndex(
                name: "IX_IncentivoApiRegla_IdApi",
                schema: "Incentivos",
                table: "IncentivoApiRegla",
                column: "IdApi");

            migrationBuilder.CreateIndex(
                name: "IX_IncentivoApiRegla_IdIncentivo",
                schema: "Incentivos",
                table: "IncentivoApiRegla",
                column: "IdIncentivo");

            migrationBuilder.CreateIndex(
                name: "IX_IncentivoApiRegla_IdRegla",
                schema: "Incentivos",
                table: "IncentivoApiRegla",
                column: "IdRegla");

            migrationBuilder.CreateIndex(
                name: "IX_IncentivoParametros_IdIncentivo",
                schema: "Incentivos",
                table: "IncentivoParametros",
                column: "IdIncentivo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiReglaEntrada",
                schema: "Incentivos");

            migrationBuilder.DropTable(
                name: "IncentivoParametros",
                schema: "Incentivos");

            migrationBuilder.DropTable(
                name: "IncentivoApiRegla",
                schema: "Incentivos");

            migrationBuilder.DropTable(
                name: "Api",
                schema: "Incentivos");

            migrationBuilder.DropTable(
                name: "Incentivo",
                schema: "Incentivos");

            migrationBuilder.DropTable(
                name: "Regla",
                schema: "Incentivos");
        }
    }
}
