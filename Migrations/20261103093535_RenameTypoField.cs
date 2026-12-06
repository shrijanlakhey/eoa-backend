using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EoaBackend.Migrations
{
    /// <inheritdoc />
    public partial class RenameTypoField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ReplacedByHash",
                table: "RefreshTokens",
                newName: "ReplacedByTokenHash");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ReplacedByTokenHash",
                table: "RefreshTokens",
                newName: "ReplacedByHash");
        }
    }
}
