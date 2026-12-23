using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialWorld.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HashtagDiscovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Hashtags_NormalizedName",
                table: "Hashtags");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedName",
                table: "Hashtags",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                collation: "Latin1_General_100_BIN2",
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Hashtags_NormalizedName",
                table: "Hashtags",
                sql: "LEN([NormalizedName]) > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Posts_Discovery_CreatedAtUtc_Id",
                table: "Posts",
                columns: new[] { "CreatedAtUtc", "Id" },
                descending: new bool[0],
                filter: "[DeletedAtUtc] IS NULL AND [ArchivedAtUtc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Posts_Discovery_CreatedAtUtc_Id",
                table: "Posts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Hashtags_NormalizedName",
                table: "Hashtags");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedName",
                table: "Hashtags",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldCollation: "Latin1_General_100_BIN2");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Hashtags_NormalizedName",
                table: "Hashtags",
                sql: "LEN([NormalizedName]) > 0");
        }
    }
}
