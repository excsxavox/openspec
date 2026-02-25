using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class ActualizarEntidadAuditableConfiguraciones : Migration
    {
        private const string TipoDatetime2 = "datetime2";
        private const string TablaUsuarioZonas = "UsuarioZonas";
        private const string TablaUsuarios = "Usuarios";
        private const string TablaUsuarioLugares = "UsuarioLugares";
        private const string TablaLugares = "Lugares";
        private const string TablaJerarquiaZonas = "JerarquiaZonas";
        private const string TablaCompanias = "Companias";
        private const string TablaCompaniaNegocios = "CompaniaNegocios";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaUsuarioZonas,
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
                table: TablaUsuarioZonas,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaUsuarios,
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
                table: TablaUsuarios,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaUsuarioLugares,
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
                table: TablaUsuarioLugares,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaLugares,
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
                table: TablaLugares,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaJerarquiaZonas,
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
                table: TablaJerarquiaZonas,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaCompanias,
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
                table: TablaCompanias,
                type: TipoDatetime2,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaCompaniaNegocios,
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
                table: TablaCompaniaNegocios,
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
                name: "UsuarioModificacion",
                table: TablaUsuarioZonas,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                table: TablaUsuarioZonas,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaUsuarios,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                table: TablaUsuarios,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaUsuarioLugares,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                table: TablaUsuarioLugares,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaLugares,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                table: TablaLugares,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaJerarquiaZonas,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                table: TablaJerarquiaZonas,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaCompanias,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                table: TablaCompanias,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioModificacion",
                table: TablaCompaniaNegocios,
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FechaModificacion",
                table: TablaCompaniaNegocios,
                type: TipoDatetime2,
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: TipoDatetime2);
        }
    }
}
