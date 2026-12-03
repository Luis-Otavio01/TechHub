using AgroVisionHub.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgroVisionHub.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261127160000_AddFields")]
public partial class AddFields : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Fields",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                AreaHectares = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                CropType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                SoilType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                PlantingDate = table.Column<DateOnly>(type: "date", nullable: true),
                ExpectedHarvestDate = table.Column<DateOnly>(type: "date", nullable: true),
                Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                BoundaryCoordinates = table.Column<string>(type: "nvarchar(max)", maxLength: 262144, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                PropertyId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Fields", field => field.Id);
                table.CheckConstraint(
                    "CK_Fields_AreaHectares_Positive",
                    "[AreaHectares] > 0");
                table.CheckConstraint(
                    "CK_Fields_Latitude_Range",
                    "[Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90");
                table.CheckConstraint(
                    "CK_Fields_Longitude_Range",
                    "[Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180");
                table.CheckConstraint(
                    "CK_Fields_HarvestAfterPlanting",
                    "[ExpectedHarvestDate] IS NULL OR [PlantingDate] IS NULL OR [ExpectedHarvestDate] >= [PlantingDate]");
                table.CheckConstraint(
                    "CK_Fields_BoundaryCoordinates_GeoJson",
                    "[BoundaryCoordinates] IS NULL OR ISJSON([BoundaryCoordinates]) = 1");
                table.ForeignKey(
                    name: "FK_Fields_Properties_PropertyId",
                    column: field => field.PropertyId,
                    principalTable: "Properties",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Fields_PropertyId_Code",
            table: "Fields",
            columns: new[] { "PropertyId", "Code" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Fields");
    }
}
