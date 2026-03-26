using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AddTablaClienteDireccion : Migration
    {
        private const string SchemaVentas = "Ventas";
        private const string TypeNvarchar100 = "nvarchar(100)";
        private const string SchemaClientes = "Clientes";
        private const string TypeDatetime2 = "datetime2";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar tabla MetodosPago solo si existe (puede no existir en algunas bases de datos)
            migrationBuilder.Sql($@"
                IF EXISTS (SELECT * FROM sys.tables WHERE name = 'MetodosPago' AND schema_id = SCHEMA_ID('{SchemaVentas}'))
                    DROP TABLE [{SchemaVentas}].[MetodosPago];
            ");

            // Eliminar columnas solo si existen (pueden no existir en algunas bases de datos)
            migrationBuilder.Sql($@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'IdCatFormaPago')
                    ALTER TABLE [{SchemaVentas}].[Ventas] DROP COLUMN [IdCatFormaPago];
            ");
            
            migrationBuilder.Sql($@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaClientes}.Contactos') AND name = 'Telefono2')
                    ALTER TABLE [{SchemaClientes}].[Contactos] DROP COLUMN [Telefono2];
            ");
            
            migrationBuilder.Sql($@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaClientes}.Contactos') AND name = 'Telefono3')
                    ALTER TABLE [{SchemaClientes}].[Contactos] DROP COLUMN [Telefono3];
            ");

            // Alterar columna UsuarioModificacion solo si existe
            migrationBuilder.Sql($@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.ZonificacionVenta') AND name = 'UsuarioModificacion')
                BEGIN
                    ALTER TABLE [{SchemaVentas}].[ZonificacionVenta] ALTER COLUMN [UsuarioModificacion] {TypeNvarchar100} NULL;
                END
            ");

            // Agregar columnas a Ventas.Ventas solo si no existen
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'AceptacionManejoInformacion')
                    ALTER TABLE [{SchemaVentas}].[Ventas] ADD [AceptacionManejoInformacion] {TypeNvarchar100} NULL;
            ");
            
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'CoberturaHasta')
                    ALTER TABLE [{SchemaVentas}].[Ventas] ADD [CoberturaHasta] {TypeDatetime2} NULL;
            ");
            
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'CoberturaMesGracia')
                    ALTER TABLE [{SchemaVentas}].[Ventas] ADD [CoberturaMesGracia] int NULL;
            ");
            
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'FechaVenta')
                    ALTER TABLE [{SchemaVentas}].[Ventas] ADD [FechaVenta] {TypeDatetime2} NULL;
            ");
            
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'IdCatPeriodo')
                    ALTER TABLE [{SchemaVentas}].[Ventas] ADD [IdCatPeriodo] {TypeNvarchar100} NULL;
            ");
            
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'IdIntervinienteEmpresa')
                    ALTER TABLE [{SchemaVentas}].[Ventas] ADD [IdIntervinienteEmpresa] uniqueidentifier NULL;
            ");
            
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Ventas') AND name = 'IdMetodosPago')
                    ALTER TABLE [{SchemaVentas}].[Ventas] ADD [IdMetodosPago] nvarchar(1000) NULL;
            ");
            
            // Agregar columnas a Ventas.Inmuebles solo si no existen
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Inmuebles') AND name = 'DetalleEstructura')
                    ALTER TABLE [{SchemaVentas}].[Inmuebles] ADD [DetalleEstructura] nvarchar(max) NULL;
            ");
            
            // Agregar columnas a Ventas.Documentos solo si no existen
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Documentos') AND name = 'CodigoDigitalizacion')
                    ALTER TABLE [{SchemaVentas}].[Documentos] ADD [CodigoDigitalizacion] nvarchar(200) NULL;
            ");
            
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaVentas}.Documentos') AND name = 'IdContratoAffinity')
                    ALTER TABLE [{SchemaVentas}].[Documentos] ADD [IdContratoAffinity] int NULL;
            ");

            // Alterar columna FechaNacimiento solo si existe
            migrationBuilder.Sql($@"
                IF EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('{SchemaClientes}.Clientes') AND name = 'FechaNacimiento')
                BEGIN
                    ALTER TABLE [{SchemaClientes}].[Clientes] ALTER COLUMN [FechaNacimiento] {TypeDatetime2} NULL;
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AceptacionManejoInformacion",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "CoberturaHasta",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "CoberturaMesGracia",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "FechaVenta",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "IdCatPeriodo",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "IdIntervinienteEmpresa",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "IdMetodosPago",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropColumn(
                name: "DetalleEstructura",
                schema: SchemaVentas,
                table: "Inmuebles");

            migrationBuilder.DropColumn(
                name: "CodigoDigitalizacion",
                schema: SchemaVentas,
                table: "Documentos");

            migrationBuilder.DropColumn(
                name: "IdContratoAffinity",
                schema: SchemaVentas,
                table: "Documentos");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: SchemaVentas,
                table: "ZonificacionVenta",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdCatFormaPago",
                schema: SchemaVentas,
                table: "Ventas",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Telefono2",
                schema: SchemaClientes,
                table: "Contactos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telefono3",
                schema: SchemaClientes,
                table: "Contactos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaNacimiento",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "MetodosPago",
                schema: SchemaVentas,
                columns: table => new
                {
                    IdMetodosPago = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdVentas = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTime>(type: TypeDatetime2, nullable: false),
                    FechaEliminacion = table.Column<DateTime>(type: TypeDatetime2, nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: TypeDatetime2, nullable: true),
                    IdCatTipoMetodoPago = table.Column<string>(type: TypeNvarchar100, maxLength: 100, nullable: false),
                    InformacionMetodoPago = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UsuarioCreacion = table.Column<string>(type: TypeNvarchar100, maxLength: 100, nullable: false),
                    UsuarioEliminacion = table.Column<string>(type: TypeNvarchar100, maxLength: 100, nullable: true),
                    UsuarioModificacion = table.Column<string>(type: TypeNvarchar100, maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetodosPago", x => x.IdMetodosPago);
                    table.ForeignKey(
                        name: "FK_MetodosPago_Ventas_IdVentas",
                        column: x => x.IdVentas,
                        principalSchema: SchemaVentas,
                        principalTable: "Ventas",
                        principalColumn: "IdVentas",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MetodosPago_IdVentas",
                schema: SchemaVentas,
                table: "MetodosPago",
                column: "IdVentas");
        }
    }
}
