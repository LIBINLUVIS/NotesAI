using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NoteAgent.Migrations
{
    /// <inheritdoc />
    public partial class altered_table_UserDoc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsEnded",
                table: "UserDocs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "UserName",
                table: "UserDocs",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsEnded",
                table: "UserDocs");

            migrationBuilder.DropColumn(
                name: "UserName",
                table: "UserDocs");
        }
    }
}
