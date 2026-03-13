using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    [Migration("20260311220000_QuitarFkIdVentasDeContactos")]
    public partial class QuitarFkIdVentasDeContactos : Migration
    {
        private const string SchemaClientes = "Clientes";
        private const string TablaContactos = "Contactos";
        private const string FkContactosVentas = "FK_Contactos_Ventas_IdVentas";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Quitar FK si existe (bases que aplicaron la versión anterior de AgregarIdVentasAContactos)
            migrationBuilder.Sql($@"
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = '{FkContactosVentas}' AND parent_object_id = OBJECT_ID('[{SchemaClientes}].[{TablaContactos}]'))
                    ALTER TABLE [{SchemaClientes}].[{TablaContactos}] DROP CONSTRAINT [{FkContactosVentas}];
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No se vuelve a crear la FK (IdVentas es solo columna de referencia)
        }
    }
}
