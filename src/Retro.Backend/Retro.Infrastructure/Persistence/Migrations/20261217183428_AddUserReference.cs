using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "Users",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE \"Users\" SET \"Reference\" = 'usr_' || lower(replace(\"Id\"::text, '-', '')) WHERE \"Reference\" IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "Reference",
                table: "Users",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Reference",
                table: "Users",
                column: "Reference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_Reference",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "Users");
        }
    }
}
