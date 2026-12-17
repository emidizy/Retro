using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Retro.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ExpandFeedbackCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_FeedbackItems_Category",
                table: "FeedbackItems");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FeedbackItems_Category",
                table: "FeedbackItems",
                sql: "\"Category\" IN ('WentWell','DidNotGoWell','Improvement','Start','Stop','Continue','Liked','Learned','Lacked','LongedFor')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_FeedbackItems_Category",
                table: "FeedbackItems");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FeedbackItems_Category",
                table: "FeedbackItems",
                sql: "\"Category\" IN ('WentWell','DidNotGoWell','Improvement')");
        }
    }
}
