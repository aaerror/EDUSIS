using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TildeEnRolSecretaria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "rol",
                keyColumn: "rol_id",
                keyValue: 4,
                column: "descripcion",
                value: "Secretaría");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "rol",
                keyColumn: "rol_id",
                keyValue: 4,
                column: "descripcion",
                value: "Secretaria");
        }
    }
}
