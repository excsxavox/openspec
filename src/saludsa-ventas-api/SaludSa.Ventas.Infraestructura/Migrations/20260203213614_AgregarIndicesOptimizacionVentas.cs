using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarIndicesOptimizacionVentas : Migration
    {
        private const string ColumnaUsuarioCreacion = "UsuarioCreacion";
        private const string ColumnaUsuarioModificacion = "UsuarioModificacion";
        private const string ColumnaFechaCreacion = "FechaCreacion";
        private const string ColumnaFechaModificacion = "FechaModificacion";
        private const string SchemaVentas = "Ventas";
        private const string SchemaClientes = "Clientes";
        private const string TypeNvarchar100 = "nvarchar(100)";
        private const string TypeDatetime2 = "datetime2";
        private const string TablaVentas = "Ventas";
        private const string TablaClientes = "Clientes";
        private const string TablaIntervinientes = "Intervinientes";
        private const string TablaInmuebles = "Inmuebles";
        private const string TablaDocumentos = "Documentos";
        private const string TablaContactos = "Contactos";
        private const string TablaClienteDireccion = "ClienteDireccion";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            // IdAffinity ya fue agregado en migración anterior, verificar antes de agregar
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Intervinientes') AND name = 'IdAffinity')
                BEGIN
                    ALTER TABLE [Clientes].[Intervinientes] ADD [IdAffinity] int NULL;
                END
            ");

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            // IdAffinity ya fue agregado en migración anterior, verificar antes de agregar
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Contactos') AND name = 'IdAffinity')
                BEGIN
                    ALTER TABLE [Clientes].[Contactos] ADD [IdAffinity] int NULL;
                END
            ");

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatProvinciaResidencia",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatProvinciaNacimiento",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatOcupacion",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatNacionalidad",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatGenero",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatEstadoCivil",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatCiudadResidencia",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            // IdAffinity ya fue agregado en migración anterior, verificar antes de agregar
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Clientes.Clientes') AND name = 'IdAffinity')
                BEGIN
                    ALTER TABLE [Clientes].[Clientes] ADD [IdAffinity] int NULL;
                END
            ");

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            // Crear índices solo si no existen (pueden existir si se usó EsquemaInicial que ya los creaba antes de recortarse)
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_Activo_IdCompania_IdClienteTipoContratante' AND object_id = OBJECT_ID('[{SchemaVentas}].[{TablaVentas}]'))
                    CREATE INDEX [IX_Ventas_Activo_IdCompania_IdClienteTipoContratante] ON [{SchemaVentas}].[{TablaVentas}] ([Activo], [IdCompania], [IdClienteTipoContratante]);
            ");
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_Activo_IdCompania_IdClienteTipoTitular' AND object_id = OBJECT_ID('[{SchemaVentas}].[{TablaVentas}]'))
                    CREATE INDEX [IX_Ventas_Activo_IdCompania_IdClienteTipoTitular] ON [{SchemaVentas}].[{TablaVentas}] ([Activo], [IdCompania], [IdClienteTipoTitular]);
            ");
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_IdClienteTipoContratante' AND object_id = OBJECT_ID('[{SchemaVentas}].[{TablaVentas}]'))
                    CREATE INDEX [IX_Ventas_IdClienteTipoContratante] ON [{SchemaVentas}].[{TablaVentas}] ([IdClienteTipoContratante]);
            ");
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_IdClienteTipoTitular' AND object_id = OBJECT_ID('[{SchemaVentas}].[{TablaVentas}]'))
                    CREATE INDEX [IX_Ventas_IdClienteTipoTitular] ON [{SchemaVentas}].[{TablaVentas}] ([IdClienteTipoTitular]);
            ");
            migrationBuilder.Sql($@"
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Ventas_IdCompania_Activo' AND object_id = OBJECT_ID('[{SchemaVentas}].[{TablaVentas}]'))
                    CREATE INDEX [IX_Ventas_IdCompania_Activo] ON [{SchemaVentas}].[{TablaVentas}] ([IdCompania], [Activo]);
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ventas_Activo_IdCompania_IdClienteTipoContratante",
                schema: SchemaVentas,
                table: TablaVentas);

            migrationBuilder.DropIndex(
                name: "IX_Ventas_Activo_IdCompania_IdClienteTipoTitular",
                schema: SchemaVentas,
                table: TablaVentas);

            migrationBuilder.DropIndex(
                name: "IX_Ventas_IdClienteTipoContratante",
                schema: SchemaVentas,
                table: TablaVentas);

            migrationBuilder.DropIndex(
                name: "IX_Ventas_IdClienteTipoTitular",
                schema: SchemaVentas,
                table: TablaVentas);

            migrationBuilder.DropIndex(
                name: "IX_Ventas_IdCompania_Activo",
                schema: SchemaVentas,
                table: TablaVentas);

            // Nota: No eliminamos IdAffinity en Down() porque fue agregado por migración anterior (20260129140000_AgregarIdAffinityAClientes)
            // Solo revertimos los cambios de esta migración (índices y campos nullable que fueron modificados)

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatProvinciaResidencia",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatProvinciaNacimiento",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatOcupacion",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatNacionalidad",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatGenero",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatEstadoCivil",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatCiudadResidencia",
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaCreacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: ColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);
        }
    }
}
