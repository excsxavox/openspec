using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class ActualizarEntidadAuditableMetodosPublicos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Actualizar valores NULL antes de cambiar a NOT NULL para evitar timeouts
            // Ventas.Ventas
            migrationBuilder.Sql(@"
                UPDATE [Ventas].[Ventas] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql(@"
                UPDATE [Ventas].[Ventas] 
                SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                WHERE [FechaModificacion] IS NULL;
            ");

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

            // Clientes.Intervinientes - Actualizar en lotes para evitar timeout
            migrationBuilder.Sql(@"
                UPDATE TOP (5000) [Clientes].[Intervinientes] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
                
                WHILE @@ROWCOUNT > 0
                BEGIN
                    UPDATE TOP (5000) [Clientes].[Intervinientes] 
                    SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                    WHERE [UsuarioModificacion] IS NULL;
                END;
            ");
            migrationBuilder.Sql(@"
                UPDATE TOP (5000) [Clientes].[Intervinientes] 
                SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                WHERE [FechaModificacion] IS NULL;
                
                WHILE @@ROWCOUNT > 0
                BEGIN
                    UPDATE TOP (5000) [Clientes].[Intervinientes] 
                    SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                    WHERE [FechaModificacion] IS NULL;
                END;
            ");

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

            // Ventas.Inmuebles
            migrationBuilder.Sql(@"
                UPDATE [Ventas].[Inmuebles] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql(@"
                UPDATE [Ventas].[Inmuebles] 
                SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                WHERE [FechaModificacion] IS NULL;
            ");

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

            // Ventas.Documentos
            migrationBuilder.Sql(@"
                UPDATE [Ventas].[Documentos] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql(@"
                UPDATE [Ventas].[Documentos] 
                SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                WHERE [FechaModificacion] IS NULL;
            ");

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

            // Clientes.Contactos
            migrationBuilder.Sql(@"
                UPDATE [Clientes].[Contactos] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql(@"
                UPDATE [Clientes].[Contactos] 
                SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                WHERE [FechaModificacion] IS NULL;
            ");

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

            // Clientes.Clientes
            migrationBuilder.Sql(@"
                UPDATE [Clientes].[Clientes] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql(@"
                UPDATE [Clientes].[Clientes] 
                SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                WHERE [FechaModificacion] IS NULL;
            ");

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

            // Clientes.ClienteDireccion
            migrationBuilder.Sql(@"
                UPDATE [Clientes].[ClienteDireccion] 
                SET [UsuarioModificacion] = ISNULL([UsuarioModificacion], N'') 
                WHERE [UsuarioModificacion] IS NULL;
            ");
            migrationBuilder.Sql(@"
                UPDATE [Clientes].[ClienteDireccion] 
                SET [FechaModificacion] = ISNULL([FechaModificacion], [FechaCreacion]) 
                WHERE [FechaModificacion] IS NULL;
            ");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Ventas",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Ventas",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Intervinientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Intervinientes",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Inmuebles",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Inmuebles",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Ventas",
                table: "Documentos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Ventas",
                table: "Documentos",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Contactos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Contactos",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "Clientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "Clientes",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                schema: "Clientes",
                table: "ClienteDireccion",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");
        }
    }
}
