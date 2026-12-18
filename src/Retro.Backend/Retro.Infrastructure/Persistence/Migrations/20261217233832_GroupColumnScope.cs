using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GroupColumnScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ColumnId",
                table: "FeedbackGroups",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "FeedbackGroups" AS g
                SET "ColumnId" = COALESCE(
                    (SELECT f."ColumnId"
                     FROM "FeedbackItems" AS f
                     WHERE f."GroupId" = g."Id"
                     ORDER BY f."CreatedAt"
                     LIMIT 1),
                    (SELECT c."Id"
                     FROM "RetrospectiveColumns" AS c
                     WHERE c."RetrospectiveId" = g."RetrospectiveId"
                     ORDER BY c."Position"
                     LIMIT 1));
                """);

            migrationBuilder.Sql("""
                UPDATE "FeedbackItems" AS f
                SET "ColumnId" = g."ColumnId"
                FROM "FeedbackGroups" AS g
                WHERE f."GroupId" = g."Id" AND f."ColumnId" <> g."ColumnId";
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ColumnId",
                table: "FeedbackGroups",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackGroups_ColumnId",
                table: "FeedbackGroups",
                column: "ColumnId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackGroups_RetrospectiveId_ColumnId",
                table: "FeedbackGroups",
                columns: new[] { "RetrospectiveId", "ColumnId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FeedbackGroups_RetrospectiveColumns_ColumnId",
                table: "FeedbackGroups",
                column: "ColumnId",
                principalTable: "RetrospectiveColumns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FeedbackGroups_RetrospectiveColumns_ColumnId",
                table: "FeedbackGroups");

            migrationBuilder.DropIndex(
                name: "IX_FeedbackGroups_ColumnId",
                table: "FeedbackGroups");

            migrationBuilder.DropIndex(
                name: "IX_FeedbackGroups_RetrospectiveId_ColumnId",
                table: "FeedbackGroups");

            migrationBuilder.DropColumn(
                name: "ColumnId",
                table: "FeedbackGroups");
        }
    }
}
