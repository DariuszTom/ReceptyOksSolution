using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReceptyOks.Api.Migrations.HomeSeeker;

/// <inheritdoc />
public partial class _20261216205256_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SearchProfiles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OwnerId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                District = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                PropertyTypes = table.Column<int>(type: "int", nullable: false),
                MinPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                MaxPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                MinAreaSqm = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                MaxAreaSqm = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                MinRooms = table.Column<int>(type: "int", nullable: true),
                ExtraCriteria = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                NotificationEmail = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                HomeLatitude = table.Column<double>(type: "float", nullable: true),
                HomeLongitude = table.Column<double>(type: "float", nullable: true),
                HomeLabel = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                LastScannedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ScanLeaseUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                ScanLeaseToken = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SearchProfiles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "HouseListings",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SearchProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Portal = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ExternalId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                PreviousPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                AreaSqm = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                Location = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                PropertyType = table.Column<int>(type: "int", nullable: false),
                DevelopmentKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                DistanceFromCenterKm = table.Column<double>(type: "float", nullable: true),
                DistanceIsApproximate = table.Column<bool>(type: "bit", nullable: false),
                Latitude = table.Column<double>(type: "float", nullable: true),
                Longitude = table.Column<double>(type: "float", nullable: true),
                CoordinatesApproximate = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                FirstSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                LastSeenAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                AiScore = table.Column<int>(type: "int", nullable: true),
                AiSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                AiProsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                AiConsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                AiPriceAssessment = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                EvaluatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IsDeleted = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_HouseListings", x => x.Id);
                table.ForeignKey(
                    name: "FK_HouseListings_SearchProfiles_SearchProfileId",
                    column: x => x.SearchProfileId,
                    principalTable: "SearchProfiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ScanRuns",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SearchProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ListingsFoundCount = table.Column<int>(type: "int", nullable: false),
                NewListingsCount = table.Column<int>(type: "int", nullable: false),
                PriceDropsCount = table.Column<int>(type: "int", nullable: false),
                EvaluatedCount = table.Column<int>(type: "int", nullable: false),
                ReportHtml = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ScanRuns", x => x.Id);
                table.ForeignKey(
                    name: "FK_ScanRuns_SearchProfiles_SearchProfileId",
                    column: x => x.SearchProfileId,
                    principalTable: "SearchProfiles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_HouseListings_AiScore",
            table: "HouseListings",
            column: "AiScore");

        migrationBuilder.CreateIndex(
            name: "IX_HouseListings_FirstSeenAt",
            table: "HouseListings",
            column: "FirstSeenAt");

        migrationBuilder.CreateIndex(
            name: "IX_HouseListings_IsDeleted",
            table: "HouseListings",
            column: "IsDeleted");

        migrationBuilder.CreateIndex(
            name: "IX_HouseListings_SearchProfileId_Portal_ExternalId",
            table: "HouseListings",
            columns: new[] { "SearchProfileId", "Portal", "ExternalId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_HouseListings_UpdatedAt",
            table: "HouseListings",
            column: "UpdatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_ScanRuns_SearchProfileId",
            table: "ScanRuns",
            column: "SearchProfileId");

        migrationBuilder.CreateIndex(
            name: "IX_ScanRuns_StartedAt",
            table: "ScanRuns",
            column: "StartedAt");

        migrationBuilder.CreateIndex(
            name: "IX_ScanRuns_Status",
            table: "ScanRuns",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_SearchProfiles_IsActive",
            table: "SearchProfiles",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_SearchProfiles_IsDeleted",
            table: "SearchProfiles",
            column: "IsDeleted");

        migrationBuilder.CreateIndex(
            name: "IX_SearchProfiles_LastScannedAt",
            table: "SearchProfiles",
            column: "LastScannedAt");

        migrationBuilder.CreateIndex(
            name: "IX_SearchProfiles_OwnerId",
            table: "SearchProfiles",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "IX_SearchProfiles_ScanLeaseToken",
            table: "SearchProfiles",
            column: "ScanLeaseToken");

        migrationBuilder.CreateIndex(
            name: "IX_SearchProfiles_ScanLeaseUntil",
            table: "SearchProfiles",
            column: "ScanLeaseUntil");

        migrationBuilder.CreateIndex(
            name: "IX_SearchProfiles_UpdatedAt",
            table: "SearchProfiles",
            column: "UpdatedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "HouseListings");

        migrationBuilder.DropTable(
            name: "ScanRuns");

        migrationBuilder.DropTable(
            name: "SearchProfiles");
    }
}
