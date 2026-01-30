using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AddTablaClienteDireccion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar tabla MetodosPago solo si existe (puede no existir en algunas bases de datos)
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'MetodosPago' AND schema_id = SCHEMA_ID('Ventas'))
                    DROP TABLE [Ventas].[MetodosPago];
            ");

            // Eliminar columnas solo si existen (pueden no existir en algunas bases de datos)
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'IdCatFormaPago')
                    ALTER TABLE [Ventas].[Ventas] DROP COLUMN [IdCatFormaPago];
            ");
            
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefono2')
                    ALTER TABLE [Clientes].[Contactos] DROP COLUMN [Telefono2];
            ");
            
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'Telefono3')
                    ALTER TABLE [Clientes].[Contactos] DROP COLUMN [Telefono3];
            ");

            // Alterar columna UsuarioModificacion solo si existe
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.ZonificacionVenta') AND name = 'UsuarioModificacion')
                BEGIN
                    ALTER TABLE [Ventas].[ZonificacionVenta] ALTER COLUMN [UsuarioModificacion] nvarchar(100) NULL;
                END
            ");

            // Agregar columnas a Ventas.Ventas solo si no existen
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'AceptacionManejoInformacion')
                    ALTER TABLE [Ventas].[Ventas] ADD [AceptacionManejoInformacion] nvarchar(100) NULL;
            ");
            
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'CoberturaHasta')
                    ALTER TABLE [Ventas].[Ventas] ADD [CoberturaHasta] datetime2 NULL;
            ");
            
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'CoberturaMesGracia')
                    ALTER TABLE [Ventas].[Ventas] ADD [CoberturaMesGracia] int NULL;
            ");
            
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'FechaVenta')
                    ALTER TABLE [Ventas].[Ventas] ADD [FechaVenta] datetime2 NULL;
            ");
            
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'IdCatPeriodo')
                    ALTER TABLE [Ventas].[Ventas] ADD [IdCatPeriodo] nvarchar(100) NULL;
            ");
            
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'IdIntervinienteEmpresa')
                    ALTER TABLE [Ventas].[Ventas] ADD [IdIntervinienteEmpresa] uniqueidentifier NULL;
            ");
            
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Ventas') AND name = 'IdMetodosPago')
                    ALTER TABLE [Ventas].[Ventas] ADD [IdMetodosPago] nvarchar(1000) NULL;
            ");
            
            // Agregar columnas a Ventas.Inmuebles solo si no existen
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Inmuebles') AND name = 'DetalleEstructura')
                    ALTER TABLE [Ventas].[Inmuebles] ADD [DetalleEstructura] nvarchar(max) NULL;
            ");
            
            // Agregar columnas a Ventas.Documentos solo si no existen
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Documentos') AND name = 'CodigoDigitalizacion')
                    ALTER TABLE [Ventas].[Documentos] ADD [CodigoDigitalizacion] nvarchar(200) NULL;
            ");
            
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Ventas.Documentos') AND name = 'IdContratoAffinity')
                    ALTER TABLE [Ventas].[Documentos] ADD [IdContratoAffinity] int NULL;
            ");

            // Alterar columna FechaNacimiento solo si existe
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Clientes') AND name = 'FechaNacimiento')
                BEGIN
                    ALTER TABLE [Clientes].[Clientes] ALTER COLUMN [FechaNacimiento] datetime2 NULL;
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AceptacionManejoInformacion",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "CoberturaHasta",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "CoberturaMesGracia",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "FechaVenta",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "IdCatPeriodo",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "IdIntervinienteEmpresa",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "IdMetodosPago",
                schema: "Ventas",
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "DetalleEstructura",
                schema: "Ventas",
                table: "Inmuebles");

            migrationBuilder.DropColumn(
                name: "CodigoDigitalizacion",
                schema: "Ventas",
                table: "Documentos");

            migrationBuilder.DropColumn(
                name: "IdContratoAffinity",
                schema: "Ventas",
                table: "Documentos");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "ZonificacionVenta",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdCatFormaPago",
                schema: "Ventas",
                table: "Ventas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Telefono2",
                schema: "Clientes",
                table: "Contactos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telefono3",
                schema: "Clientes",
                table: "Contactos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaNacimiento",
                schema: "Clientes",
                table: "Clientes",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "MetodosPago",
                schema: "Ventas",
                columns: table => new
                {
                    IdMetodosPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IdCatTipoMetodoPago = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    InformacionMetodoPago = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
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

            migrationBuilder.CreateIndex(
                name: "IX_MetodosPago_IdVentas",
                schema: "Ventas",
                table: "MetodosPago",
                column: "IdVentas");
        }
    }
}
