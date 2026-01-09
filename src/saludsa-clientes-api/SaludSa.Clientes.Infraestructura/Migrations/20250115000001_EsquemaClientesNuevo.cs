using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Clientes.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class EsquemaClientesNuevo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Clientes");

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
                    IdCatProvincia = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IdCatCiudad = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Celular = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CorreoElectronico = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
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
                    FechaNacimiento = table.Column<DateTime>(type: "date", nullable: true),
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
                name: "Contactos",
                schema: "Clientes",
                columns: table => new
                {
                    IdContactos = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdClientes = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Identificacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Telefono1 = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Contactos",
                schema: "Clientes");

            migrationBuilder.DropTable(
                name: "Clientes",
                schema: "Clientes");

            migrationBuilder.DropTable(
                name: "Personas",
                schema: "Clientes");

            migrationBuilder.DropSchema(
                name: "Clientes");
        }
    }
}
