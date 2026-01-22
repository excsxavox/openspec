using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Requerimientos.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCamposProductoPlanAffinity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "IdProducto",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdProductoAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IdPlan",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdPlanAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IdProducto",
                schema: "AtencionCliente",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "IdProductoAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "IdPlan",
                schema: "AtencionCliente",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "IdPlanAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes");

            migrationBuilder.DropColumn(
                name: "IdAffinity",
                schema: "AtencionCliente",
                table: "Solicitudes");
        }
    }
}
