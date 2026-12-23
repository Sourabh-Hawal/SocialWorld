using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialWorld.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PostsAndMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Hashtags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_Hashtags_CreatedAtUtc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hashtags", x => x.Id);
                    table.CheckConstraint("CK_Hashtags_Name", "LEN([Name]) > 0");
                    table.CheckConstraint("CK_Hashtags_NormalizedName", "LEN([NormalizedName]) > 0");
                });

            migrationBuilder.CreateTable(
                name: "Posts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0)
                        .Annotation("Relational:DefaultConstraintName", "DF_Posts_Kind"),
                    Caption = table.Column<string>(type: "nvarchar(2200)", maxLength: 2200, nullable: true),
                    Location = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_Posts_CreatedAtUtc"),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_Posts_UpdatedAtUtc"),
                    ArchivedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    DeletedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Posts", x => x.Id);
                    table.CheckConstraint("CK_Posts_ArchiveDelete", "[DeletedAtUtc] IS NULL OR [ArchivedAtUtc] IS NULL OR [ArchivedAtUtc] <= [DeletedAtUtc]");
                    table.CheckConstraint("CK_Posts_Caption", "[Caption] IS NULL OR LEN([Caption]) > 0");
                    table.CheckConstraint("CK_Posts_Kind", "[Kind] = 0");
                    table.CheckConstraint("CK_Posts_Location", "[Location] IS NULL OR LEN([Location]) > 0");
                    table.ForeignKey(
                        name: "FK_Posts_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PostHashtags",
                columns: table => new
                {
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HashtagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostHashtags", x => new { x.PostId, x.HashtagId });
                    table.ForeignKey(
                        name: "FK_PostHashtags_Hashtags_HashtagId",
                        column: x => x.HashtagId,
                        principalTable: "Hashtags",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PostHashtags_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PostMedia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    AltText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_PostMedia_CreatedAtUtc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostMedia", x => x.Id);
                    table.CheckConstraint("CK_PostMedia_AltText", "[AltText] IS NULL OR LEN([AltText]) > 0");
                    table.CheckConstraint("CK_PostMedia_Position", "[Position] >= 0");
                    table.ForeignKey(
                        name: "FK_PostMedia_MediaAssets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "MediaAssets",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PostMedia_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PostUserTags",
                columns: table => new
                {
                    PostId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TaggedUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_PostUserTags_CreatedAtUtc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PostUserTags", x => new { x.PostId, x.TaggedUserId });
                    table.ForeignKey(
                        name: "FK_PostUserTags_AspNetUsers_TaggedUserId",
                        column: x => x.TaggedUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PostUserTags_Posts_PostId",
                        column: x => x.PostId,
                        principalTable: "Posts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "UQ_Hashtags_NormalizedName",
                table: "Hashtags",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PostHashtags_HashtagId_PostId",
                table: "PostHashtags",
                columns: new[] { "HashtagId", "PostId" });

            migrationBuilder.CreateIndex(
                name: "IX_PostMedia_AssetId",
                table: "PostMedia",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "UQ_PostMedia_PostId_AssetId",
                table: "PostMedia",
                columns: new[] { "PostId", "AssetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_PostMedia_PostId_Position",
                table: "PostMedia",
                columns: new[] { "PostId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Posts_UserId_CreatedAtUtc",
                table: "Posts",
                columns: new[] { "UserId", "CreatedAtUtc", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_PostUserTags_TaggedUserId",
                table: "PostUserTags",
                column: "TaggedUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PostHashtags");

            migrationBuilder.DropTable(
                name: "PostMedia");

            migrationBuilder.DropTable(
                name: "PostUserTags");

            migrationBuilder.DropTable(
                name: "Hashtags");

            migrationBuilder.DropTable(
                name: "Posts");
        }
    }
}
