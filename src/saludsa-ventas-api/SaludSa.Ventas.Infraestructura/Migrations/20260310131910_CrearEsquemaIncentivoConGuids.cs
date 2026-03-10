using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class CrearEsquemaIncentivoConGuids : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Limpieza del esquema Incentivos anterior (int PKs) ──────────────────
            // Elimina tablas y registros de historial en caso de que existieran
            // migraciones previas con identificadores int que fueron suprimidas.
            migrationBuilder.Sql("""
                IF OBJECT_ID('[Incentivos].[ApiReglaEntrada]',   'U') IS NOT NULL DROP TABLE [Incentivos].[ApiReglaEntrada];
                IF OBJECT_ID('[Incentivos].[IncentivoApiRegla]', 'U') IS NOT NULL DROP TABLE [Incentivos].[IncentivoApiRegla];
                IF OBJECT_ID('[Incentivos].[IncentivoParametros]','U') IS NOT NULL DROP TABLE [Incentivos].[IncentivoParametros];
                IF OBJECT_ID('[Incentivos].[Regla]',             'U') IS NOT NULL DROP TABLE [Incentivos].[Regla];
                IF OBJECT_ID('[Incentivos].[Incentivo]',         'U') IS NOT NULL DROP TABLE [Incentivos].[Incentivo];
                IF OBJECT_ID('[Incentivos].[Api]',               'U') IS NOT NULL DROP TABLE [Incentivos].[Api];
                DELETE FROM [dbo].[__EFMigrationsHistory]
                WHERE [MigrationId] IN (
                    '20260309174023_CrearEsquemaIncentivos',
                    '20260309200000_AgregarRelacionesEsquemaIncentivos'
                );
                """);
            // ───────────────────────────────────────────────────────────────────────

            // Condicional por si ya fue eliminado en una migración anterior
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas')
                    DROP INDEX [IX_Documentos_IdVentas] ON [Ventas].[Documentos];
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
                    IdTipoIncentivo = table.Column<int>(type: "int", nullable: false),
                    IdCompania = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_Incentivo", x => x.IdIncentivo);
                });

            migrationBuilder.CreateTable(
                name: "Regla",
                schema: "Incentivos",
                columns: table => new
                {
                    IdRegla = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdApi = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.ForeignKey(
                        name: "FK_Regla_Api_IdApi",
                        column: x => x.IdApi,
                        principalSchema: "Incentivos",
                        principalTable: "Api",
                        principalColumn: "IdApi",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncentivoParametros",
                schema: "Incentivos",
                columns: table => new
                {
                    IdIncentivoParametros = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdIncentivo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdTipoIncentivo = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ParametroRegla = table.Column<string>(type: "nvarchar(max)", nullable: true),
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
                    IdApi = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdRegla = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                        name: "FK_ApiReglaEntrada_Api_IdApi",
                        column: x => x.IdApi,
                        principalSchema: "Incentivos",
                        principalTable: "Api",
                        principalColumn: "IdApi",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApiReglaEntrada_IncentivoApiRegla_IdIncentivoApiRegla",
                        column: x => x.IdIncentivoApiRegla,
                        principalSchema: "Incentivos",
                        principalTable: "IncentivoApiRegla",
                        principalColumn: "IdIncentivoApiRegla",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ApiReglaEntrada_Regla_IdRegla",
                        column: x => x.IdRegla,
                        principalSchema: "Incentivos",
                        principalTable: "Regla",
                        principalColumn: "IdRegla",
                        onDelete: ReferentialAction.Restrict);
                });

            // Índices no relacionados con Incentivos — condicionales por si ya existen en la BD
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Intervinientes_Activo_IdCompania')
                    CREATE INDEX [IX_Intervinientes_Activo_IdCompania] ON [Clientes].[Intervinientes] ([Activo], [IdCompania]);

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Documentos_IdVentas_NumeroCertificado')
                    CREATE INDEX [IX_Documentos_IdVentas_NumeroCertificado] ON [Ventas].[Documentos] ([IdVentas], [NumeroCertificado])
                    WHERE [NumeroCertificado] IS NOT NULL;

                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Activo_FechaCreacion')
                    CREATE INDEX [IX_Clientes_Activo_FechaCreacion] ON [Clientes].[Clientes] ([Activo], [FechaCreacion] DESC);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_ApiReglaEntrada_IdApi",
                schema: "Incentivos",
                table: "ApiReglaEntrada",
                column: "IdApi");

            migrationBuilder.CreateIndex(
                name: "IX_ApiReglaEntrada_IdIncentivoApiRegla",
                schema: "Incentivos",
                table: "ApiReglaEntrada",
                column: "IdIncentivoApiRegla");

            migrationBuilder.CreateIndex(
                name: "IX_ApiReglaEntrada_IdRegla",
                schema: "Incentivos",
                table: "ApiReglaEntrada",
                column: "IdRegla");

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

            migrationBuilder.CreateIndex(
                name: "IX_Regla_IdApi",
                schema: "Incentivos",
                table: "Regla",
                column: "IdApi");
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
                name: "Incentivo",
                schema: "Incentivos");

            migrationBuilder.DropTable(
                name: "Regla",
                schema: "Incentivos");

            migrationBuilder.DropTable(
                name: "Api",
                schema: "Incentivos");

            migrationBuilder.DropIndex(
                name: "IX_Intervinientes_Activo_IdCompania",
                schema: "Clientes",
                table: "Intervinientes");

            migrationBuilder.DropIndex(
                name: "IX_Documentos_IdVentas_NumeroCertificado",
                schema: "Ventas",
                table: "Documentos");

            migrationBuilder.DropIndex(
                name: "IX_Clientes_Activo_FechaCreacion",
                schema: "Clientes",
                table: "Clientes");

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_IdVentas",
                schema: "Ventas",
                table: "Documentos",
                column: "IdVentas");
        }
    }
}
