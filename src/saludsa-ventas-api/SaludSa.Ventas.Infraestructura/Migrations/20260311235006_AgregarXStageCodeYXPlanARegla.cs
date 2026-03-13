using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaludSa.Ventas.Infraestructura.Migrations
{
    /// <inheritdoc />
    public partial class AgregarXStageCodeYXPlanARegla : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "XPlan",
                schema: "Incentivos",
                table: "Regla",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "XStageCode",
                schema: "Incentivos",
                table: "Regla",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "XPlan",
                schema: "Incentivos",
                table: "Regla");

            migrationBuilder.DropColumn(
                name: "XStageCode",
                schema: "Incentivos",
                table: "Regla");
        }
    }
}
