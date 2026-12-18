using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReviewModeState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsReviewModeActive",
                table: "Retrospectives",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ReviewFilter",
                table: "Retrospectives",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "All");

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewFilterParticipantId",
                table: "Retrospectives",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewSpeakerParticipantId",
                table: "Retrospectives",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Retrospectives_ReviewFilter",
                table: "Retrospectives",
                sql: "\"ReviewFilter\" IN ('All','Participant','Anonymous')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Retrospectives_ReviewFilter",
                table: "Retrospectives");

            migrationBuilder.DropColumn(
                name: "IsReviewModeActive",
                table: "Retrospectives");

            migrationBuilder.DropColumn(
                name: "ReviewFilter",
                table: "Retrospectives");

            migrationBuilder.DropColumn(
                name: "ReviewFilterParticipantId",
                table: "Retrospectives");

            migrationBuilder.DropColumn(
                name: "ReviewSpeakerParticipantId",
                table: "Retrospectives");
        }
    }
}
