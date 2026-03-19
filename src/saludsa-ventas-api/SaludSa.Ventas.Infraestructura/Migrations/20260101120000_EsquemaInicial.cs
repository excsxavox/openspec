using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Crea solo los esquemas y tablas base que el resto de migraciones asumen existentes.
    /// No incluye: Incentivos (20260310153946), TEMP_* (20260212/20260213), ClienteDireccion (20260128000000),
    /// ni columnas que añaden 20260120143823, 20260127210934, 20260206160241, 20260311120000.
    /// </summary>
    public partial class EsquemaInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "Clientes");
            migrationBuilder.EnsureSchema(name: "Ventas");

            migrationBuilder.CreateTable(
                name: "Intervinientes",
                schema: "Clientes",
                columns: table => new
                {
                    IdIntervinientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoIdentificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NumeroIdentificacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Nombres = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Apellidos = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RazonSocial = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NombreComercial = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GiroNegocio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IdCatProvincia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCatCiudad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Celular = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CorreoElectronico = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_Intervinientes", x => x.IdIntervinientes);
                });

            migrationBuilder.CreateTable(
                name: "Ventas",
                schema: "Ventas",
                columns: table => new
                {
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentasPadre = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClienteTipoContratante = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClienteTipoTitular = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdIntervinienteTipoFacturacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdGrupoProducto = table.Column<int>(type: "int", nullable: false),
                    IdProducto = table.Column<int>(type: "int", nullable: false),
                    IdPlan = table.Column<int>(type: "int", nullable: false),
                    IdCatPeriodicidadPago = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IdCatEtapa = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdCatEstado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdCatTipoVenta = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdVendedor = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdJerarquiaZona = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdLugar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                name: "ZonificacionVenta",
                schema: "Ventas",
                columns: table => new
                {
                    IdZonificacionVenta = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdLugar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZonificacionVenta", x => x.IdZonificacionVenta);
                });

            migrationBuilder.CreateTable(
                name: "Clientes",
                schema: "Clientes",
                columns: table => new
                {
                    IdClientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdIntervinientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatGenero = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCatEstadoCivil = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCatNacionalidad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCatProvinciaNacimiento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FechaNacimiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdCatProvinciaResidencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCatCiudadResidencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCatOcupacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NombreEmpresaTrabajo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdCatProvinciaTrabajo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdCatCiudadTrabajo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TelefonoTrabajo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_Clientes", x => x.IdClientes);
                    table.ForeignKey(
                        name: "FK_Clientes_Intervinientes_IdIntervinientes",
                        column: x => x.IdIntervinientes,
                        principalSchema: "Clientes",
                        principalTable: "Intervinientes",
                        principalColumn: "IdIntervinientes",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Documentos",
                schema: "Ventas",
                columns: table => new
                {
                    IdDocumentos = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoDocumento = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NumeroCertificado = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Repositorio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Tamanio = table.Column<int>(type: "int", nullable: false),
                    IdCatEstadoDocumento = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IdGeneradoPorUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReferenciaExterna = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                name: "Inmuebles",
                schema: "Ventas",
                columns: table => new
                {
                    IdInmuebles = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoBien = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdCatProvincia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdCatCiudad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CallePrincipal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CalleSecundaria = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Sector = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombreConjunto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NumeroManzana = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NumeroCasa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Numeracion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AnioConstruccion = table.Column<int>(type: "int", nullable: true),
                    NumeroPisos = table.Column<int>(type: "int", nullable: true),
                    DistanciaMarMetros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    EsRegionInsular = table.Column<bool>(type: "bit", nullable: true),
                    EsZonaUrbana = table.Column<bool>(type: "bit", nullable: true),
                    CumpleValidaciones = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_Inmuebles", x => x.IdInmuebles);
                    table.ForeignKey(
                        name: "FK_Inmuebles_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "IdVentas",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Contactos",
                schema: "Clientes",
                columns: table => new
                {
                    IdContactos = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoContacto = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Telefonos = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IdAffinity = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_Contactos", x => x.IdContactos);
                    table.ForeignKey(
                        name: "FK_Contactos_Clientes_IdClientes",
                        column: x => x.IdClientes,
                        principalSchema: "Clientes",
                        principalTable: "Clientes",
                        principalColumn: "IdClientes",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MetodosPago",
                schema: "Clientes",
                columns: table => new
                {
                    IdMetodosPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoMetodoPago = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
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
                        name: "FK_MetodosPago_Clientes_IdClientes",
                        column: x => x.IdClientes,
                        principalSchema: "Clientes",
                        principalTable: "Clientes",
                        principalColumn: "IdClientes",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_Activo_FechaCreacion",
                schema: "Clientes",
                table: "Clientes",
                columns: new[] { "Activo", "FechaCreacion" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_IdAffinity",
                schema: "Clientes",
                table: "Clientes",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_IdIntervinientes",
                schema: "Clientes",
                table: "Clientes",
                column: "IdIntervinientes");

            migrationBuilder.CreateIndex(
                name: "IX_Contactos_IdAffinity",
                schema: "Clientes",
                table: "Contactos",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Contactos_IdClientes_Identificacion",
                schema: "Clientes",
                table: "Contactos",
                columns: new[] { "IdClientes", "Identificacion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_IdAffinity",
                schema: "Ventas",
                table: "Documentos",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Documentos_IdVentas_NumeroCertificado",
                schema: "Ventas",
                table: "Documentos",
                columns: new[] { "IdVentas", "NumeroCertificado" },
                filter: "[NumeroCertificado] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Inmuebles_IdVentas",
                schema: "Ventas",
                table: "Inmuebles",
                column: "IdVentas",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Intervinientes_Activo_IdCompania",
                schema: "Clientes",
                table: "Intervinientes",
                columns: new[] { "Activo", "IdCompania" });

            migrationBuilder.CreateIndex(
                name: "IX_Intervinientes_IdAffinity",
                schema: "Clientes",
                table: "Intervinientes",
                column: "IdAffinity",
                filter: "[IdAffinity] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Intervinientes_IdCompania_NumeroIdentificacion",
                schema: "Clientes",
                table: "Intervinientes",
                columns: new[] { "IdCompania", "NumeroIdentificacion" });

            migrationBuilder.CreateIndex(
                name: "IX_MetodosPago_IdClientes",
                schema: "Clientes",
                table: "MetodosPago",
                column: "IdClientes");

            // Índices IX_Ventas_Activo_*, IX_Ventas_IdClienteTipo*, IX_Ventas_IdCompania_Activo los crea 20260203213614_AgregarIndicesOptimizacionVentas
            migrationBuilder.CreateIndex(
                name: "IX_Ventas_IdVentasPadre",
                schema: "Ventas",
                table: "Ventas",
                column: "IdVentasPadre");

            migrationBuilder.CreateIndex(
                name: "IX_ZonificacionVenta_Activo",
                schema: "Ventas",
                table: "ZonificacionVenta",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_ZonificacionVenta_IdCompania",
                schema: "Ventas",
                table: "ZonificacionVenta",
                column: "IdCompania");

            migrationBuilder.CreateIndex(
                name: "IX_ZonificacionVenta_IdLugar",
                schema: "Ventas",
                table: "ZonificacionVenta",
                column: "IdLugar");

            migrationBuilder.CreateIndex(
                name: "IX_ZonificacionVenta_IdUsuario",
                schema: "Ventas",
                table: "ZonificacionVenta",
                column: "IdUsuario");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Contactos", schema: "Clientes");
            migrationBuilder.DropTable(name: "Documentos", schema: "Ventas");
            migrationBuilder.DropTable(name: "Inmuebles", schema: "Ventas");
            migrationBuilder.DropTable(name: "MetodosPago", schema: "Clientes");
            migrationBuilder.DropTable(name: "ZonificacionVenta", schema: "Ventas");
            migrationBuilder.DropTable(name: "Ventas", schema: "Ventas");
            migrationBuilder.DropTable(name: "Clientes", schema: "Clientes");
            migrationBuilder.DropTable(name: "Intervinientes", schema: "Clientes");
        }
    }
}
