using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Requerimientos.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class RenombrarCodigoPaisAIdCatCodigoPais : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Renombrar CodigoPais a IdCatCodigoPais y cambiar el tamaño para soportar GUIDs
            migrationBuilder.RenameColumn(
                name: "CodigoPais",
                schema: "AtencionCliente",
                table: "TelefonosContacto",
                newName: "IdCatCodigoPais");

            migrationBuilder.AlterColumn<string>(
                name: "IdCatCodigoPais",
                schema: "AtencionCliente",
                table: "TelefonosContacto",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(10)",
                oldMaxLength: 10);

            // Cambios en la tabla Solicitudes
            migrationBuilder.DropColumn(
                name: "IdPlanAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "IdProductoAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes");

            migrationBuilder.RenameColumn(
                name: "IdProducto",
                schema: "AtencionCliente",
                table: "Solicitudes",
                newName: "IdVenta");

            migrationBuilder.RenameColumn(
                name: "IdPlan",
                schema: "AtencionCliente",
                table: "Solicitudes",
                newName: "IdEjecutivoCallCenter");

            migrationBuilder.AddColumn<string>(
                name: "IdEjecutivoCallCenterAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revertir cambios en Solicitudes
            migrationBuilder.DropColumn(
                name: "IdEjecutivoCallCenterAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes");

            migrationBuilder.RenameColumn(
                name: "IdVenta",
                schema: "AtencionCliente",
                table: "Solicitudes",
                newName: "IdProducto");

            migrationBuilder.RenameColumn(
                name: "IdEjecutivoCallCenter",
                schema: "AtencionCliente",
                table: "Solicitudes",
                newName: "IdPlan");

            migrationBuilder.AddColumn<int>(
                name: "IdPlanAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdProductoAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "int",
                nullable: true);

            // Revertir cambios en TelefonosContacto: cambiar tamaño y renombrar
            migrationBuilder.AlterColumn<string>(
                name: "IdCatCodigoPais",
                schema: "AtencionCliente",
                table: "TelefonosContacto",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.RenameColumn(
                name: "IdCatCodigoPais",
                schema: "AtencionCliente",
                table: "TelefonosContacto",
                newName: "CodigoPais");
        }
    }
}
