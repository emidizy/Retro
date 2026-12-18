using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PlanLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlanLimits",
                columns: table => new
                {
                    Plan = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MaxWorkspaces = table.Column<int>(type: "integer", nullable: true),
                    MaxTeamsPerWorkspace = table.Column<int>(type: "integer", nullable: true),
                    MaxMembersPerWorkspace = table.Column<int>(type: "integer", nullable: true),
                    MaxParticipantsPerRetrospective = table.Column<int>(type: "integer", nullable: true),
                    HistoryDays = table.Column<int>(type: "integer", nullable: true),
                    AllowsNonClassicTemplates = table.Column<bool>(type: "boolean", nullable: false),
                    AllowsCustomColumns = table.Column<bool>(type: "boolean", nullable: false),
                    AllowsCsvExport = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanLimits", x => x.Plan);
                });

            migrationBuilder.InsertData(
                table: "PlanLimits",
                columns: new[] { "Plan", "AllowsCsvExport", "AllowsCustomColumns", "AllowsNonClassicTemplates", "HistoryDays", "MaxMembersPerWorkspace", "MaxParticipantsPerRetrospective", "MaxTeamsPerWorkspace", "MaxWorkspaces" },
                values: new object[,]
                {
                    { "Free", false, false, false, 30, 8, 8, 1, 1 },
                    { "Pro", true, true, true, null, null, null, null, null }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlanLimits");
        }
    }
}
