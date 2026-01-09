using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Ventas");

            migrationBuilder.EnsureSchema(
                name: "Pagos");

            migrationBuilder.EnsureSchema(
                name: "Inmuebles");

            migrationBuilder.CreateTable(
                name: "DatosInmuebles",
                schema: "Inmuebles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProvinciaCatalogoId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IdCiudad = table.Column<int>(type: "int", nullable: false),
                    IdTipoEstructura = table.Column<int>(type: "int", nullable: false),
                    CallePrincipal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Numeracion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CalleSecundaria = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Sector = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NombreConjunto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NumeroManzana = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NumeroCasa = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatosInmuebles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MetodoPagos",
                schema: "Pagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClienteTipo = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetodoPagos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VentaClientes",
                schema: "Ventas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdClienteTipo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdCatRol = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_VentaClientes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TipoEstructuras",
                schema: "Inmuebles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdDatosInmuebles = table.Column<int>(type: "int", nullable: false),
                    ParteEstructura = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MaterialCatalogoId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipoEstructuras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TipoEstructuras_DatosInmuebles_IdDatosInmuebles",
                        column: x => x.IdDatosInmuebles,
                        principalSchema: "Inmuebles",
                        principalTable: "DatosInmuebles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ValidacionesInmuebles",
                schema: "Inmuebles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdDatosInmuebles = table.Column<int>(type: "int", nullable: false),
                    AnioConstruccion = table.Column<int>(type: "int", nullable: false),
                    NumeroPisos = table.Column<int>(type: "int", nullable: false),
                    DistanciaMarMetros = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EsRegionInsular = table.Column<bool>(type: "bit", nullable: false),
                    EsZonaUrbana = table.Column<bool>(type: "bit", nullable: false),
                    CumpleValidaciones = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValidacionesInmuebles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ValidacionesInmuebles_DatosInmuebles_IdDatosInmuebles",
                        column: x => x.IdDatosInmuebles,
                        principalSchema: "Inmuebles",
                        principalTable: "DatosInmuebles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagoVentas",
                schema: "Pagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdMetodoPagos = table.Column<int>(type: "int", nullable: false),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaPago = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagoVentas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagoVentas_MetodoPagos_IdMetodoPagos",
                        column: x => x.IdMetodoPagos,
                        principalSchema: "Pagos",
                        principalTable: "MetodoPagos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TarjetaCreditos",
                schema: "Pagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdMetodoPagos = table.Column<int>(type: "int", nullable: false),
                    NumeroTarjeta = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TitularTarjeta = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FechaExpiracion = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TipoTarjeta = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TarjetaCreditos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TarjetaCreditos_MetodoPagos_IdMetodoPagos",
                        column: x => x.IdMetodoPagos,
                        principalSchema: "Pagos",
                        principalTable: "MetodoPagos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransferenciaBancarias",
                schema: "Pagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdMetodoPagos = table.Column<int>(type: "int", nullable: false),
                    NombreBanco = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NumeroCuenta = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TipoCuenta = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferenciaBancarias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancarias_MetodoPagos_IdMetodoPagos",
                        column: x => x.IdMetodoPagos,
                        principalSchema: "Pagos",
                        principalTable: "MetodoPagos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ventas",
                schema: "Ventas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVentaClientes = table.Column<int>(type: "int", nullable: false),
                    IdCompania = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IdUsuarioUnico = table.Column<int>(type: "int", nullable: false),
                    IdUbicacionNodo = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ventas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ventas_VentaClientes_IdVentaClientes",
                        column: x => x.IdVentaClientes,
                        principalSchema: "Ventas",
                        principalTable: "VentaClientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DatosFacturaciones",
                schema: "Pagos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    IdPagoVentas = table.Column<int>(type: "int", nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NumeroIdentificacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatosFacturaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DatosFacturaciones_PagoVentas_IdPagoVentas",
                        column: x => x.IdPagoVentas,
                        principalSchema: "Pagos",
                        principalTable: "PagoVentas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Digitalizaciones",
                schema: "Ventas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    IdAlmacenamientoBlob = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Digitalizaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Digitalizaciones_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlanVentas",
                schema: "Ventas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    IdGrupoProducto = table.Column<int>(type: "int", nullable: false),
                    IdProducto = table.Column<int>(type: "int", nullable: false),
                    IdPlan = table.Column<int>(type: "int", nullable: false),
                    PeriodicidadPagoCatalogoId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FormaPago = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanVentas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanVentas_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Certificaciones",
                schema: "Ventas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdVentas = table.Column<int>(type: "int", nullable: false),
                    IdCertificacionExterna = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    GeneradoEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IdGeneradoPorUsuario = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DigitalizacionId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Certificaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Certificaciones_Digitalizaciones_DigitalizacionId",
                        column: x => x.DigitalizacionId,
                        principalSchema: "Ventas",
                        principalTable: "Digitalizaciones",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Certificaciones_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: "Ventas",
                        principalTable: "Ventas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Certificaciones_DigitalizacionId",
                schema: "Ventas",
                table: "Certificaciones",
                column: "DigitalizacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Certificaciones_IdCertificacionExterna",
                schema: "Ventas",
                table: "Certificaciones",
                column: "IdCertificacionExterna",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Certificaciones_IdVentas",
                schema: "Ventas",
                table: "Certificaciones",
                column: "IdVentas",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DatosFacturaciones_IdPagoVentas",
                schema: "Pagos",
                table: "DatosFacturaciones",
                column: "IdPagoVentas",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Digitalizaciones_IdVentas",
                schema: "Ventas",
                table: "Digitalizaciones",
                column: "IdVentas");

            migrationBuilder.CreateIndex(
                name: "IX_PagoVentas_IdMetodoPagos",
                schema: "Pagos",
                table: "PagoVentas",
                column: "IdMetodoPagos");

            migrationBuilder.CreateIndex(
                name: "IX_PlanVentas_IdVentas",
                schema: "Ventas",
                table: "PlanVentas",
                column: "IdVentas");

            migrationBuilder.CreateIndex(
                name: "IX_TarjetaCreditos_IdMetodoPagos",
                schema: "Pagos",
                table: "TarjetaCreditos",
                column: "IdMetodoPagos",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TipoEstructuras_IdDatosInmuebles",
                schema: "Inmuebles",
                table: "TipoEstructuras",
                column: "IdDatosInmuebles");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancarias_IdMetodoPagos",
                schema: "Pagos",
                table: "TransferenciaBancarias",
                column: "IdMetodoPagos",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValidacionesInmuebles_IdDatosInmuebles",
                schema: "Inmuebles",
                table: "ValidacionesInmuebles",
                column: "IdDatosInmuebles",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_IdVentaClientes",
                schema: "Ventas",
                table: "Ventas",
                column: "IdVentaClientes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Certificaciones",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "DatosFacturaciones",
                schema: "Pagos");

            migrationBuilder.DropTable(
                name: "PlanVentas",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "TarjetaCreditos",
                schema: "Pagos");

            migrationBuilder.DropTable(
                name: "TipoEstructuras",
                schema: "Inmuebles");

            migrationBuilder.DropTable(
                name: "TransferenciaBancarias",
                schema: "Pagos");

            migrationBuilder.DropTable(
                name: "ValidacionesInmuebles",
                schema: "Inmuebles");

            migrationBuilder.DropTable(
                name: "Digitalizaciones",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "PagoVentas",
                schema: "Pagos");

            migrationBuilder.DropTable(
                name: "DatosInmuebles",
                schema: "Inmuebles");

            migrationBuilder.DropTable(
                name: "Ventas",
                schema: "Ventas");

            migrationBuilder.DropTable(
                name: "MetodoPagos",
                schema: "Pagos");

            migrationBuilder.DropTable(
                name: "VentaClientes",
                schema: "Ventas");
        }
    }
}
