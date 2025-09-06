using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoteAgent.Migrations
{
    /// <inheritdoc />
    public partial class _20250831_UserDoc_AddedNewCol_ContentCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ContentCount",
                table: "UserDocs",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContentCount",
                table: "UserDocs");
        }
    }
}
