using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TeamMembershipAndNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TeamAccessScope",
                table: "WorkspaceMembers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "AllTeams");

            migrationBuilder.AddColumn<bool>(
                name: "AllowsSummarySharing",
                table: "PlanLimits",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AllowsTeamNotifications",
                table: "PlanLimits",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "SummaryShares",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RetrospectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    SharedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SharedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SummaryShares", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SummaryShares_Retrospectives_RetrospectiveId",
                        column: x => x.RetrospectiveId,
                        principalTable: "Retrospectives",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SummaryShares_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SummaryShares_Users_SharedByUserId",
                        column: x => x.SharedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TeamMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeamId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeamMembers_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TeamMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "PlanLimits",
                keyColumn: "Plan",
                keyValue: "Free",
                columns: new[] { "AllowsSummarySharing", "AllowsTeamNotifications" },
                values: new object[] { false, false });

            migrationBuilder.UpdateData(
                table: "PlanLimits",
                keyColumn: "Plan",
                keyValue: "Pro",
                columns: new[] { "AllowsSummarySharing", "AllowsTeamNotifications" },
                values: new object[] { true, true });

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkspaceMembers_TeamAccessScope",
                table: "WorkspaceMembers",
                sql: "\"TeamAccessScope\" IN ('SelectedTeams','AllTeams')");

            migrationBuilder.CreateIndex(
                name: "IX_SummaryShares_RetrospectiveId_TeamId",
                table: "SummaryShares",
                columns: new[] { "RetrospectiveId", "TeamId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SummaryShares_SharedByUserId",
                table: "SummaryShares",
                column: "SharedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_SummaryShares_TeamId",
                table: "SummaryShares",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_TeamId_UserId",
                table: "TeamMembers",
                columns: new[] { "TeamId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TeamMembers_UserId",
                table: "TeamMembers",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SummaryShares");

            migrationBuilder.DropTable(
                name: "TeamMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkspaceMembers_TeamAccessScope",
                table: "WorkspaceMembers");

            migrationBuilder.DropColumn(
                name: "TeamAccessScope",
                table: "WorkspaceMembers");

            migrationBuilder.DropColumn(
                name: "AllowsSummarySharing",
                table: "PlanLimits");

            migrationBuilder.DropColumn(
                name: "AllowsTeamNotifications",
                table: "PlanLimits");
        }
    }
}
