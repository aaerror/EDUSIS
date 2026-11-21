using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class IndicesUnicosLegajoYCuilDeDocente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_DOCENTE_CUIL",
                table: "docente",
                column: "cuil",
                unique: true,
                filter: "[cuil] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DOCENTE_LEGAJO",
                table: "docente",
                column: "legajo",
                unique: true,
                filter: "[legajo] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DOCENTE_CUIL",
                table: "docente");

            migrationBuilder.DropIndex(
                name: "IX_DOCENTE_LEGAJO",
                table: "docente");
        }
    }
}
