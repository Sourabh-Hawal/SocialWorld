using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialWorld.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Reels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Posts_Kind",
                table: "Posts");

            migrationBuilder.CreateTable(
                name: "ReelViews",
                columns: table => new
                {
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViewerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ViewedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_ReelViews_ViewedAtUtc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReelViews", x => new { x.PostId, x.ViewerId });
                    table.ForeignKey(
                        name: "FK_ReelViews_AspNetUsers_ViewerId",
                        column: x => x.ViewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ReelViews_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Posts_Kind",
                table: "Posts",
                sql: "[Kind] IN (0, 1)");

            migrationBuilder.CreateIndex(
                name: "IX_ReelViews_PostId_ViewedAtUtc",
                table: "ReelViews",
                columns: new[] { "PostId", "ViewedAtUtc", "ViewerId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReelViews_ViewerId",
                table: "ReelViews",
                column: "ViewerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReelViews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Posts_Kind",
                table: "Posts");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Posts_Kind",
                table: "Posts",
                sql: "[Kind] = 0");
        }
    }
}
