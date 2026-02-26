using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class ActualizarEntidadAuditableMetodosPublicos : Migration
    {
        private const string NombreColumnaFechaModificacion = "FechaModificacion";
        private const string NombreColumnaUsuarioModificacion = "UsuarioModificacion";
        private const string TipoDatetime2 = "datetime2";
        private const string TipoNvarchar100 = "nvarchar(100)";
        private const string SchemaVentas = "Ventas";
        private const string SchemaClientes = "Clientes";
        private const string TablaVentas = "Ventas";
        private const string TablaIntervinientes = "Intervinientes";
        private const string TablaInmuebles = "Inmuebles";
        private const string TablaDocumentos = "Documentos";
        private const string TablaContactos = "Contactos";
        private const string TablaClientes = "Clientes";
        private const string TablaClienteDireccion = "ClienteDireccion";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Actualizar valores NULL antes de cambiar a NOT NULL para evitar timeouts
            // Ventas.Ventas
            migrationBuilder.Sql($@"
                UPDATE [{SchemaVentas}].[{TablaVentas}] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql($@"
                UPDATE [{SchemaVentas}].[{TablaVentas}] 
                SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                WHERE [{NombreColumnaFechaModificacion}] IS NULL;
            ");

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            // Clientes.Intervinientes - Actualizar en lotes para evitar timeout
            migrationBuilder.Sql($@"
                UPDATE TOP (5000) [{SchemaClientes}].[{TablaIntervinientes}] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
                
                WHILE @@ROWCOUNT > 0
                BEGIN
                    UPDATE TOP (5000) [{SchemaClientes}].[{TablaIntervinientes}] 
                    SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                    WHERE [UsuarioModificacion] IS NULL;
                END;
            ");
            migrationBuilder.Sql($@"
                UPDATE TOP (5000) [{SchemaClientes}].[{TablaIntervinientes}] 
                SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                WHERE [{NombreColumnaFechaModificacion}] IS NULL;
                
                WHILE @@ROWCOUNT > 0
                BEGIN
                    UPDATE TOP (5000) [{SchemaClientes}].[{TablaIntervinientes}] 
                    SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                    WHERE [{NombreColumnaFechaModificacion}] IS NULL;
                END;
            ");

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            // Ventas.Inmuebles
            migrationBuilder.Sql($@"
                UPDATE [{SchemaVentas}].[{TablaInmuebles}] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql($@"
                UPDATE [{SchemaVentas}].[{TablaInmuebles}] 
                SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                WHERE [{NombreColumnaFechaModificacion}] IS NULL;
            ");

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            // Ventas.Documentos
            migrationBuilder.Sql($@"
                UPDATE [{SchemaVentas}].[{TablaDocumentos}] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql($@"
                UPDATE [{SchemaVentas}].[{TablaDocumentos}] 
                SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                WHERE [{NombreColumnaFechaModificacion}] IS NULL;
            ");

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            // Clientes.Contactos
            migrationBuilder.Sql($@"
                UPDATE [{SchemaClientes}].[{TablaContactos}] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql($@"
                UPDATE [{SchemaClientes}].[{TablaContactos}] 
                SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                WHERE [{NombreColumnaFechaModificacion}] IS NULL;
            ");

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            // Clientes.Clientes
            migrationBuilder.Sql($@"
                UPDATE [{SchemaClientes}].[{TablaClientes}] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql($@"
                UPDATE [{SchemaClientes}].[{TablaClientes}] 
                SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                WHERE [{NombreColumnaFechaModificacion}] IS NULL;
            ");

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            // Clientes.ClienteDireccion
            migrationBuilder.Sql($@"
                UPDATE [{SchemaClientes}].[{TablaClienteDireccion}] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql($@"
                UPDATE [{SchemaClientes}].[{TablaClienteDireccion}] 
                SET [{NombreColumnaFechaModificacion}] = ISNULL([{NombreColumnaFechaModificacion}], [FechaCreacion]) 
                WHERE [{NombreColumnaFechaModificacion}] IS NULL;
            ");

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaVentas,
                table: TablaVentas,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaIntervinientes,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaVentas,
                table: TablaInmuebles,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaVentas,
                table: TablaDocumentos,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaContactos,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClientes,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: NombreColumnaUsuarioModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TipoNvarchar100,
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: TipoNvarchar100,
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: NombreColumnaFechaModificacion,
                schema: SchemaClientes,
                table: TablaClienteDireccion,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);
        }
    }
}
