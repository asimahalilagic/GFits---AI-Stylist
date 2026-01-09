using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GFits.StylistAgent.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OutfitRecommendations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    OutfitRequestId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductIds = table.Column<string>(type: "TEXT", nullable: false),
                    Score = table.Column<double>(type: "REAL", nullable: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutfitRecommendations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OutfitRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BodyMeasurements_HeightCm = table.Column<double>(type: "REAL", nullable: false),
                    BodyMeasurements_BustCm = table.Column<double>(type: "REAL", nullable: false),
                    BodyMeasurements_WaistCm = table.Column<double>(type: "REAL", nullable: false),
                    BodyMeasurements_HipsCm = table.Column<double>(type: "REAL", nullable: false),
                    Preferences = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "BLOB", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutfitRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Brand = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    BodyMeasurements_HeightCm = table.Column<double>(type: "REAL", nullable: false),
                    BodyMeasurements_BustCm = table.Column<double>(type: "REAL", nullable: false),
                    BodyMeasurements_WaistCm = table.Column<double>(type: "REAL", nullable: false),
                    BodyMeasurements_HipsCm = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "OutfitRecommendations_PrimaryColors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    OutfitRecommendationId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutfitRecommendations_PrimaryColors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OutfitRecommendations_PrimaryColors_OutfitRecommendations_OutfitRecommendationId",
                        column: x => x.OutfitRecommendationId,
                        principalTable: "OutfitRecommendations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Products_Colors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products_Colors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_Colors_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Products_StyleTags",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Value = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products_StyleTags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Products_StyleTags_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TrendTag",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Value = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ProductId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrendTag", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TrendTag_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles_ColorPreferences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles_ColorPreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserProfiles_ColorPreferences_UserProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserProfiles_StylePreferences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Value = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserProfiles_StylePreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserProfiles_StylePreferences_UserProfiles_UserId",
                        column: x => x.UserId,
                        principalTable: "UserProfiles",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OutfitRecommendations_PrimaryColors_OutfitRecommendationId",
                table: "OutfitRecommendations_PrimaryColors",
                column: "OutfitRecommendationId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_Colors_ProductId",
                table: "Products_Colors",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_Products_StyleTags_ProductId",
                table: "Products_StyleTags",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_TrendTag_ProductId",
                table: "TrendTag",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_ColorPreferences_UserId",
                table: "UserProfiles_ColorPreferences",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserProfiles_StylePreferences_UserId",
                table: "UserProfiles_StylePreferences",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OutfitRecommendations_PrimaryColors");

            migrationBuilder.DropTable(
                name: "OutfitRequests");

            migrationBuilder.DropTable(
                name: "Products_Colors");

            migrationBuilder.DropTable(
                name: "Products_StyleTags");

            migrationBuilder.DropTable(
                name: "TrendTag");

            migrationBuilder.DropTable(
                name: "UserProfiles_ColorPreferences");

            migrationBuilder.DropTable(
                name: "UserProfiles_StylePreferences");

            migrationBuilder.DropTable(
                name: "OutfitRecommendations");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropTable(
                name: "UserProfiles");
        }
    }
}
