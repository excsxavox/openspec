using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Autenticacion.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarSesionRefreshTokenHistorialAcceso : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Autenticacion");

            migrationBuilder.EnsureSchema(
                name: "seguridad");

            migrationBuilder.CreateTable(
                name: "EventosAuditoria",
                schema: "Autenticacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TipoEvento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: false),
                    UserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DatosAdicionales = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosAuditoria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IntentosIncorrectos",
                schema: "Autenticacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    IpAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: false),
                    UserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MotivoFallo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IntentosIncorrectos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RefreshToken",
                schema: "seguridad",
                columns: table => new
                {
                    IdRefreshToken = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdSesion = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    FechaEmision = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaExpiracion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EstaRevocado = table.Column<bool>(type: "bit", nullable: false),
                    FechaRevocacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRevocacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IdTokenPredecesor = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IpOrigen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshToken", x => x.IdRefreshToken);
                });

            migrationBuilder.CreateTable(
                name: "Sesion",
                schema: "seguridad",
                columns: table => new
                {
                    IdSesion = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaUltimaActividad = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaExpiracion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IpOrigen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UserAgentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    EstaActiva = table.Column<bool>(type: "bit", nullable: false),
                    MotivoFinalizacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FechaFinalizacion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sesion", x => x.IdSesion);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioHistorialAcceso",
                schema: "seguridad",
                columns: table => new
                {
                    IdHistorialAcceso = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdUsuario = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TipoEvento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IpOrigen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Pais = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Ciudad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UserAgentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    FechaEvento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResultadoEvento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NivelRiesgo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DetallesAdicionales = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CodigoRespuesta = table.Column<int>(type: "int", nullable: true),
                    TiempoEjecucion = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioHistorialAcceso", x => x.IdHistorialAcceso);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EventosAuditoria_IdUsuario",
                schema: "Autenticacion",
                table: "EventosAuditoria",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_EventosAuditoria_IdUsuario_Timestamp",
                schema: "Autenticacion",
                table: "EventosAuditoria",
                columns: new[] { "IdUsuario", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_EventosAuditoria_Timestamp",
                schema: "Autenticacion",
                table: "EventosAuditoria",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_EventosAuditoria_TipoEvento",
                schema: "Autenticacion",
                table: "EventosAuditoria",
                column: "TipoEvento");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosIncorrectos_IdUsuario",
                schema: "Autenticacion",
                table: "IntentosIncorrectos",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosIncorrectos_IdUsuario_Timestamp",
                schema: "Autenticacion",
                table: "IntentosIncorrectos",
                columns: new[] { "IdUsuario", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_IntentosIncorrectos_IpAddress",
                schema: "Autenticacion",
                table: "IntentosIncorrectos",
                column: "IpAddress");

            migrationBuilder.CreateIndex(
                name: "IX_IntentosIncorrectos_Timestamp",
                schema: "Autenticacion",
                table: "IntentosIncorrectos",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_IdSesion",
                schema: "seguridad",
                table: "RefreshToken",
                column: "IdSesion");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_IdUsuario",
                schema: "seguridad",
                table: "RefreshToken",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_TokenHash",
                schema: "seguridad",
                table: "RefreshToken",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sesion_IdUsuario",
                schema: "seguridad",
                table: "Sesion",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_Sesion_IdUsuario_EstaActiva",
                schema: "seguridad",
                table: "Sesion",
                columns: new[] { "IdUsuario", "EstaActiva" });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioHistorialAcceso_FechaEvento",
                schema: "seguridad",
                table: "UsuarioHistorialAcceso",
                column: "FechaEvento");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioHistorialAcceso_IdUsuario",
                schema: "seguridad",
                table: "UsuarioHistorialAcceso",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioHistorialAcceso_TipoEvento",
                schema: "seguridad",
                table: "UsuarioHistorialAcceso",
                column: "TipoEvento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EventosAuditoria",
                schema: "Autenticacion");

            migrationBuilder.DropTable(
                name: "IntentosIncorrectos",
                schema: "Autenticacion");

            migrationBuilder.DropTable(
                name: "RefreshToken",
                schema: "seguridad");

            migrationBuilder.DropTable(
                name: "Sesion",
                schema: "seguridad");

            migrationBuilder.DropTable(
                name: "UsuarioHistorialAcceso",
                schema: "seguridad");
        }
    }
}
