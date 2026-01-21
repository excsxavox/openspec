using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Usuarios.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class PermitirCodigoCompaniaNullYRemoverIndiceUnico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Eliminar el índice único
            migrationBuilder.DropIndex(
                name: "IX_Companias_CodigoCompania",
                table: "Companias");

            // Alterar la columna para permitir NULL
            migrationBuilder.AlterColumn<string>(
                name: "CodigoCompania",
                table: "Companias",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Revertir: hacer la columna NOT NULL
            migrationBuilder.AlterColumn<string>(
                name: "CodigoCompania",
                table: "Companias",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            // Revertir: recrear el índice único
            migrationBuilder.CreateIndex(
                name: "IX_Companias_CodigoCompania",
                table: "Companias",
                column: "CodigoCompania",
                unique: true);
        }
    }
}
