using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class HacerNullableFechaModificacionYUsuarioModificacion : Migration
    {
        private const string TablaZonificacionVenta = "ZonificacionVenta";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Hacer nullable FechaModificacion y UsuarioModificacion en todas las tablas que heredan de EntidadAuditable
            
            // Tabla Ventas.Ventas
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Ventas",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Ventas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Clientes.Clientes
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Clientes",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Clientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Clientes.Intervinientes
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Intervinientes",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Intervinientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Clientes.Contactos
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Contactos",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Contactos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Clientes.MetodosPago
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "MetodosPago",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "MetodosPago",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Clientes.ClienteDireccion
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Ventas.Documentos
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Documentos",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Documentos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Ventas.Inmuebles
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Inmuebles",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Inmuebles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);

            // Tabla Ventas.ZonificacionVenta
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: TablaZonificacionVenta,
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: TablaZonificacionVenta,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revertir cambios: hacer no nullable FechaModificacion y UsuarioModificacion
            
            // Tabla Ventas.Ventas
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Ventas",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Ventas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Clientes.Clientes
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Clientes",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Clientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Clientes.Intervinientes
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Intervinientes",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Intervinientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Clientes.Contactos
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Contactos",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Contactos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Clientes.MetodosPago
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "MetodosPago",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "MetodosPago",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Clientes.ClienteDireccion
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Ventas.Documentos
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Documentos",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Documentos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Ventas.Inmuebles
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Inmuebles",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Inmuebles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            // Tabla Ventas.ZonificacionVenta
            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: TablaZonificacionVenta,
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: TablaZonificacionVenta,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);
        }
    }
}
