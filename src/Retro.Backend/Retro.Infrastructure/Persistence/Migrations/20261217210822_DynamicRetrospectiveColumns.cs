using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DynamicRetrospectiveColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_FeedbackItems_Category",
                table: "FeedbackItems");

            migrationBuilder.CreateTable(
                name: "RetrospectiveColumns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RetrospectiveId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetrospectiveColumns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetrospectiveColumns_Retrospectives_RetrospectiveId",
                        column: x => x.RetrospectiveId,
                        principalTable: "Retrospectives",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddColumn<Guid>(
                name: "ColumnId",
                table: "FeedbackItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO "RetrospectiveColumns" ("Id", "RetrospectiveId", "Title", "Position", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), r."Id", d.title, d.position, NOW(), NULL
                FROM "Retrospectives" AS r
                INNER JOIN (VALUES
                    ('Classic', 0, 'What went well'),
                    ('Classic', 1, 'What didn''t go well'),
                    ('Classic', 2, 'Ideas for improvement'),
                    ('StartStopContinue', 0, 'Start'),
                    ('StartStopContinue', 1, 'Stop'),
                    ('StartStopContinue', 2, 'Continue'),
                    ('FourLs', 0, 'Liked'),
                    ('FourLs', 1, 'Learned'),
                    ('FourLs', 2, 'Lacked'),
                    ('FourLs', 3, 'Longed for')
                ) AS d(template, position, title) ON d.template = r."TemplateType";
                """);

            migrationBuilder.Sql("""
                UPDATE "FeedbackItems" AS f
                SET "ColumnId" = c."Id"
                FROM (VALUES
                    ('Classic', 'WentWell', 0),
                    ('Classic', 'DidNotGoWell', 1),
                    ('Classic', 'Improvement', 2),
                    ('StartStopContinue', 'Start', 0),
                    ('StartStopContinue', 'Stop', 1),
                    ('StartStopContinue', 'Continue', 2),
                    ('FourLs', 'Liked', 0),
                    ('FourLs', 'Learned', 1),
                    ('FourLs', 'Lacked', 2),
                    ('FourLs', 'LongedFor', 3)
                ) AS m(template, category, position)
                INNER JOIN "Retrospectives" AS r ON r."TemplateType" = m.template
                INNER JOIN "RetrospectiveColumns" AS c
                    ON c."RetrospectiveId" = r."Id" AND c."Position" = m.position
                WHERE f."RetrospectiveId" = r."Id" AND f."Category" = m.category;
                """);

            migrationBuilder.Sql("""
                UPDATE "FeedbackItems" AS f
                SET "ColumnId" = (
                    SELECT c."Id"
                    FROM "RetrospectiveColumns" AS c
                    WHERE c."RetrospectiveId" = f."RetrospectiveId"
                    ORDER BY c."Position"
                    LIMIT 1)
                WHERE f."ColumnId" IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ColumnId",
                table: "FeedbackItems",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "Category",
                table: "FeedbackItems");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackItems_ColumnId",
                table: "FeedbackItems",
                column: "ColumnId");

            migrationBuilder.CreateIndex(
                name: "IX_RetrospectiveColumns_RetrospectiveId_Position",
                table: "RetrospectiveColumns",
                columns: new[] { "RetrospectiveId", "Position" });

            migrationBuilder.AddForeignKey(
                name: "FK_FeedbackItems_RetrospectiveColumns_ColumnId",
                table: "FeedbackItems",
                column: "ColumnId",
                principalTable: "RetrospectiveColumns",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FeedbackItems_RetrospectiveColumns_ColumnId",
                table: "FeedbackItems");

            migrationBuilder.DropIndex(
                name: "IX_FeedbackItems_ColumnId",
                table: "FeedbackItems");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "FeedbackItems",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "FeedbackItems" AS f
                SET "Category" = COALESCE(
                    CASE r."TemplateType"
                        WHEN 'Classic' THEN CASE c."Position"
                            WHEN 0 THEN 'WentWell'
                            WHEN 1 THEN 'DidNotGoWell'
                            ELSE 'Improvement'
                        END
                        WHEN 'StartStopContinue' THEN CASE c."Position"
                            WHEN 0 THEN 'Start'
                            WHEN 1 THEN 'Stop'
                            ELSE 'Continue'
                        END
                        WHEN 'FourLs' THEN CASE c."Position"
                            WHEN 0 THEN 'Liked'
                            WHEN 1 THEN 'Learned'
                            WHEN 2 THEN 'Lacked'
                            ELSE 'LongedFor'
                        END
                    END,
                    'Improvement')
                FROM "RetrospectiveColumns" AS c
                INNER JOIN "Retrospectives" AS r ON r."Id" = c."RetrospectiveId"
                WHERE c."Id" = f."ColumnId";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "FeedbackItems",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "ColumnId",
                table: "FeedbackItems");

            migrationBuilder.DropTable(
                name: "RetrospectiveColumns");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FeedbackItems_Category",
                table: "FeedbackItems",
                sql: "\"Category\" IN ('WentWell','DidNotGoWell','Improvement','Start','Stop','Continue','Liked','Learned','Lacked','LongedFor')");
        }
    }
}
