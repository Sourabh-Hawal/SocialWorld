using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialWorld.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UserProfilesAndMediaAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MediaAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ByteLength = table.Column<long>(type: "bigint", nullable: false),
                    Width = table.Column<int>(type: "int", nullable: true),
                    Height = table.Column<int>(type: "int", nullable: true),
                    DurationSeconds = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    ProcessingStatus = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0)
                        .Annotation("Relational:DefaultConstraintName", "DF_MediaAssets_ProcessingStatus"),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_MediaAssets_CreatedAtUtc"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaAssets", x => x.Id);
                    table.UniqueConstraint("AK_MediaAssets_Id_OwnerUserId", x => new { x.Id, x.OwnerUserId });
                    table.CheckConstraint("CK_MediaAssets_ByteLength", "[ByteLength] > 0");
                    table.CheckConstraint("CK_MediaAssets_ContentType", "LEN([ContentType]) > 0");
                    table.CheckConstraint("CK_MediaAssets_Duration", "[DurationSeconds] IS NULL OR [DurationSeconds] >= 0");
                    table.CheckConstraint("CK_MediaAssets_Height", "[Height] IS NULL OR [Height] > 0");
                    table.CheckConstraint("CK_MediaAssets_Status", "[ProcessingStatus] IN (0, 1)");
                    table.CheckConstraint("CK_MediaAssets_StorageKey", "LEN([StorageKey]) > 0");
                    table.CheckConstraint("CK_MediaAssets_Width", "[Width] IS NULL OR [Width] > 0");
                    table.ForeignKey(
                        name: "FK_MediaAssets_AspNetUsers_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Website = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    Location = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AvatarAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                        .Annotation("Relational:DefaultConstraintName", "DF_UserProfiles_UpdatedAtUtc"),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.UserId);
                    table.CheckConstraint("CK_UserProfiles_Bio", "[Bio] IS NULL OR LEN([Bio]) > 0");
                    table.CheckConstraint("CK_UserProfiles_Location", "[Location] IS NULL OR LEN([Location]) > 0");
                    table.CheckConstraint("CK_UserProfiles_Website", "[Website] IS NULL OR LEN([Website]) > 0");
                    table.ForeignKey(
                        name: "FK_UserProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserProfiles_MediaAssets_Avatar",
                        columns: x => new { x.AvatarAssetId, x.UserId },
                        principalTable: "MediaAssets",
                        principalColumns: new[] { "Id", "OwnerUserId" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_MediaAssets_OwnerUserId",
                table: "MediaAssets",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_MediaAssets_StorageKey",
                table: "MediaAssets",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_AvatarAssetId_UserId",
                table: "UserProfiles",
                columns: new[] { "AvatarAssetId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "UQ_UserProfiles_AvatarAssetId",
                table: "UserProfiles",
                column: "AvatarAssetId",
                unique: true,
                filter: "[AvatarAssetId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserProfiles");

            migrationBuilder.DropTable(
                name: "MediaAssets");
        }
    }
}
