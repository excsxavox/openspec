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
        private const string SchemaVentas = "Ventas";
        private const string TypeNvarchar100 = "nvarchar(100)";
        private const string SchemaClientes = "Clientes";
        private const string TypeDatetime2 = "datetime2";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: "Ventas",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaVentas,
                table: "Ventas",
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: "Intervinientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: "Intervinientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "Intervinientes",
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaClientes,
                table: "Intervinientes",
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
                table: "Inmuebles",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaVentas,
                table: "Inmuebles",
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: "Documentos",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaVentas,
                table: "Documentos",
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: "Contactos",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: "Contactos",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "Contactos",
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaClientes,
                table: "Contactos",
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
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatProvinciaResidencia",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatProvinciaNacimiento",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatOcupacion",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatNacionalidad",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatGenero",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatEstadoCivil",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "IdCatCiudadResidencia",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaClientes,
                table: "Clientes",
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
                table: "ClienteDireccion",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "ClienteDireccion",
                type: TypeDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2);

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Activo_IdCompania_IdClienteTipoContratante",
                schema: SchemaVentas,
                table: "Ventas",
                columns: new[] { "Activo", "IdCompania", "IdClienteTipoContratante" });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_Activo_IdCompania_IdClienteTipoTitular",
                schema: SchemaVentas,
                table: "Ventas",
                columns: new[] { "Activo", "IdCompania", "IdClienteTipoTitular" });

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_IdClienteTipoContratante",
                schema: SchemaVentas,
                table: "Ventas",
                column: "IdClienteTipoContratante");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_IdClienteTipoTitular",
                schema: SchemaVentas,
                table: "Ventas",
                column: "IdClienteTipoTitular");

            migrationBuilder.CreateIndex(
                name: "IX_Ventas_IdCompania_Activo",
                schema: SchemaVentas,
                table: "Ventas",
                columns: new[] { "IdCompania", "Activo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ventas_Activo_IdCompania_IdClienteTipoContratante",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_Activo_IdCompania_IdClienteTipoTitular",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_IdClienteTipoContratante",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_IdClienteTipoTitular",
                schema: SchemaVentas,
                table: "Ventas");

            migrationBuilder.DropIndex(
                name: "IX_Ventas_IdCompania_Activo",
                schema: SchemaVentas,
                table: "Ventas");

            // Nota: No eliminamos IdAffinity en Down() porque fue agregado por migración anterior (20260129140000_AgregarIdAffinityAClientes)
            // Solo revertimos los cambios de esta migración (índices y campos nullable que fueron modificados)

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: "Ventas",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaVentas,
                table: "Ventas",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: "Intervinientes",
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
                table: "Intervinientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "Intervinientes",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaClientes,
                table: "Intervinientes",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: "Inmuebles",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaVentas,
                table: "Inmuebles",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioCreacion,
                schema: SchemaVentas,
                table: "Documentos",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaVentas,
                table: "Documentos",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: "Contactos",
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
                table: "Contactos",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "Contactos",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaClientes,
                table: "Contactos",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: "Clientes",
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
                table: "Clientes",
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
                table: "Clientes",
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
                table: "Clientes",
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
                table: "Clientes",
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
                table: "Clientes",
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
                table: "Clientes",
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
                table: "Clientes",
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
                table: "Clientes",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaCreacion",
                schema: SchemaClientes,
                table: "Clientes",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: ColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: "ClienteDireccion",
                type: TypeNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TypeNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: SchemaClientes,
                table: "ClienteDireccion",
                type: TypeDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TypeDatetime2,
                oldNullable: true);
        }
    }
}
