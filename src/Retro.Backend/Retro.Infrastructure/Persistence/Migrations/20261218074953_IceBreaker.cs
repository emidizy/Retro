using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IceBreaker : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Retrospectives_Status",
                table: "Retrospectives");

            migrationBuilder.AddColumn<int>(
                name: "IceBreakerSpeakerIndex",
                table: "Retrospectives",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IceBreakerTopicIndex",
                table: "Retrospectives",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "IceBreakerTurnOrder",
                table: "Retrospectives",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Retrospectives_Status",
                table: "Retrospectives",
                sql: "\"Status\" IN ('Draft','Collecting','IceBreaker','Discussing','Completed')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Retrospectives_Status",
                table: "Retrospectives");

            migrationBuilder.DropColumn(
                name: "IceBreakerSpeakerIndex",
                table: "Retrospectives");

            migrationBuilder.DropColumn(
                name: "IceBreakerTopicIndex",
                table: "Retrospectives");

            migrationBuilder.DropColumn(
                name: "IceBreakerTurnOrder",
                table: "Retrospectives");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Retrospectives_Status",
                table: "Retrospectives",
                sql: "\"Status\" IN ('Draft','Collecting','Discussing','Completed')");
        }
    }
}
