using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class EsquemaVentasNuevo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Ventas");

            migrationBuilder.CreateTable(
                name: "Ventas",
                schema: "Ventas",
                columns: table => new
                {
                    IdVentas = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVentasPadre = table.Column<int>(type: "int", nullable: true),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClienteTipoContratante = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClienteTipoTitular = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdPersonaTipoFacturacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdGrupoProducto = table.Column<int>(type: "int", nullable: false),
                    IdProducto = table.Column<int>(type: "int", nullable: false),
                    IdPlan = table.Column<int>(type: "int", nullable: false),
                    IdCatPeriodicidadPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IdCatFormaPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatEtapa = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatEstado = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoVenta = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IdVendedor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdJerarquiaZona = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdLugar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ventas", x => x.IdVentas);
                    table.ForeignKey(
                        name: "FK_Ventas_Ventas_IdVentasPadre",
                        column: x => x.IdVentasPadre,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "IdVentas",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Documentos",
                schema: "Ventas",
                columns: table => new
                {
                    IdDocumentos = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    IdCatTipoDocumento = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroCertificado = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Repositorio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Tamanio = table.Column<int>(type: "int", nullable: false),
                    IdCatEstadoDocumento = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdGeneradoPorUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReferenciaExterna = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documentos", x => x.IdDocumentos);
                    table.ForeignKey(
                        name: "FK_Documentos_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "IdVentas",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MetodosPago",
                schema: "Ventas",
                columns: table => new
                {
                    IdMetodosPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    IdCatTipoMetodoPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InformacionMetodoPago = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetodosPago", x => x.IdMetodosPago);
                    table.ForeignKey(
                        name: "FK_MetodosPago_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "IdVentas",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Inmuebles",
                schema: "Ventas",
                columns: table => new
                {
                    IdInmuebles = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    IdCatTipoBien = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatProvincia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatCiudad = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CallePrincipal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CalleSecundaria = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Sector = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NombreConjunto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NumeroManzana = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NumeroCasa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    AnioConstruccion = table.Column<int>(type: "int", nullable: true),
                    NumeroPisos = table.Column<int>(type: "int", nullable: true),
                    DetalleEstructura = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DistanciaMarMetros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    EsRegionInsular = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    EsZonaUrbana = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CumpleValidaciones = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Inmuebles", x => x.IdInmuebles);
                    table.ForeignKey(
                        name: "FK_Inmuebles_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "IdVentas",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_IdVentasPadre",
                schema: "Ventas",
                table: "Ventas",
                column: "IdVentasPadre");

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_IdVentas",
                schema: "Ventas",
                table: "Documentos",
                column: "IdVentas");

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_NumeroCertificado",
                schema: "Ventas",
                table: "Documentos",
                column: "NumeroCertificado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MetodosPago_IdVentas",
                schema: "Ventas",
                table: "MetodosPago",
                column: "IdVentas");

            migrationBuilder.CreateIndex(
                name: "IX_Inmuebles_IdVentas",
                schema: "Ventas",
                table: "Inmuebles",
                column: "IdVentas",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Documentos",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "MetodosPago",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "Inmuebles",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "Ventas",
                schema: "Ventas");

            migrationBuilder.DropSchema(
                name: "Ventas");
        }
    }
}
