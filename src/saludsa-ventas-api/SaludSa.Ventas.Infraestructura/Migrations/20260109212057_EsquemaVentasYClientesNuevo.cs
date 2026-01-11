using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class EsquemaVentasYClientesNuevo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Clientes");

            migrationBuilder.EnsureSchema(
                name: "Ventas");

            migrationBuilder.CreateTable(
                name: "Personas",
                schema: "Clientes",
                columns: table => new
                {
                    IdPersonas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoIdentificacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroIdentificacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IdCatProvincia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatCiudad = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Celular = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CorreoElectronico = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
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
                    table.PrimaryKey("PK_Personas", x => x.IdPersonas);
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
                name: "Clientes",
                schema: "Clientes",
                columns: table => new
                {
                    IdClientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdPersonas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatGenero = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatEstadoCivil = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatNacionalidad = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatProvinciaNacimiento = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaNacimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdCatProvinciaResidencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatCiudadResidencia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatOcupacion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NombreEmpresaTrabajo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IdCatProvinciaTrabajo = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IdCatCiudadTrabajo = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TelefonoTrabajo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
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
                    table.PrimaryKey("PK_Clientes", x => x.IdClientes);
                    table.ForeignKey(
                        name: "FK_Clientes_Personas_IdPersonas",
                        column: x => x.IdPersonas,
                        principalSchema: "Clientes",
                        principalTable: "Personas",
                        principalColumn: "IdPersonas",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Documentos",
                schema: "Ventas",
                columns: table => new
                {
                    IdDocumentos = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoDocumento = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroCertificado = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Repositorio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Tamanio = table.Column<int>(type: "int", nullable: false),
                    IdCatEstadoDocumento = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdGeneradoPorUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReferenciaExterna = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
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
                name: "Inmuebles",
                schema: "Ventas",
                columns: table => new
                {
                    IdInmuebles = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatTipoBien = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatProvincia = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatCiudad = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CallePrincipal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CalleSecundaria = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Sector = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombreConjunto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    NumeroManzana = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NumeroCasa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AnioConstruccion = table.Column<int>(type: "int", nullable: true),
                    NumeroPisos = table.Column<int>(type: "int", nullable: true),
                    DistanciaMarMetros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    EsRegionInsular = table.Column<bool>(type: "bit", nullable: true),
                    EsZonaUrbana = table.Column<bool>(type: "bit", nullable: true),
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

            migrationBuilder.CreateTable(
                name: "MetodosPago",
                schema: "Ventas",
                columns: table => new
                {
                    IdMetodosPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                name: "Contactos",
                schema: "Clientes",
                columns: table => new
                {
                    IdContactos = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Telefono1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Telefono2 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Telefono3 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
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
                    table.PrimaryKey("PK_Contactos", x => x.IdContactos);
                    table.ForeignKey(
                        name: "FK_Contactos_Clientes_IdClientes",
                        column: x => x.IdClientes,
                        principalSchema: "Clientes",
                        principalTable: "Clientes",
                        principalColumn: "IdClientes",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clientes_IdPersonas",
                schema: "Clientes",
                table: "Clientes",
                column: "IdPersonas",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contactos_IdClientes",
                schema: "Clientes",
                table: "Contactos",
                column: "IdClientes");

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
                name: "IX_Inmuebles_IdVentas",
                schema: "Ventas",
                table: "Inmuebles",
                column: "IdVentas",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MetodosPago_IdVentas",
                schema: "Ventas",
                table: "MetodosPago",
                column: "IdVentas");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_IdVentasPadre",
                schema: "Ventas",
                table: "Ventas",
                column: "IdVentasPadre");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Contactos",
                schema: "Clientes");

            migrationBuilder.DropTable(
                name: "Documentos",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "Inmuebles",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "MetodosPago",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "Clientes",
                schema: "Clientes");

            migrationBuilder.DropTable(
                name: "Ventas",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "Personas",
                schema: "Clientes");
        }
    }
}
