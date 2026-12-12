using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ActivoDelDocenteDerivadoDelPeriodo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "activo",
                table: "docente");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "activo",
                table: "docente",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Sin esto la columna volvería en false para todos: el estado se recalcula desde la
            // fecha de baja, que es la regla que la reemplazó.
            migrationBuilder.Sql("UPDATE docente SET activo = CASE WHEN fecha_fin IS NULL THEN 1 ELSE 0 END;");
        }
    }
}
