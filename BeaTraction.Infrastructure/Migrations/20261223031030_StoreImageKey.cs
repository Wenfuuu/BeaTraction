using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeaTraction.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StoreImageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "image_url",
                table: "attractions",
                newName: "image_key");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "image_key",
                table: "attractions",
                newName: "image_url");
        }
    }
}
