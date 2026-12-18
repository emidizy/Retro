using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PrivateFeedbackDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeedbackDrafts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RetrospectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParticipantId = table.Column<Guid>(type: "uuid", nullable: false),
                    ColumnId = table.Column<Guid>(type: "uuid", nullable: false),
                    Content = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    IsAnonymous = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackDrafts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbackDrafts_RetrospectiveColumns_ColumnId",
                        column: x => x.ColumnId,
                        principalTable: "RetrospectiveColumns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeedbackDrafts_RetrospectiveParticipants_ParticipantId",
                        column: x => x.ParticipantId,
                        principalTable: "RetrospectiveParticipants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeedbackDrafts_Retrospectives_RetrospectiveId",
                        column: x => x.RetrospectiveId,
                        principalTable: "Retrospectives",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackDrafts_ColumnId",
                table: "FeedbackDrafts",
                column: "ColumnId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackDrafts_ParticipantId",
                table: "FeedbackDrafts",
                column: "ParticipantId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackDrafts_RetrospectiveId_ParticipantId",
                table: "FeedbackDrafts",
                columns: new[] { "RetrospectiveId", "ParticipantId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeedbackDrafts");
        }
    }
}
