using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgroVisionHub.Migrations
{
    /// <inheritdoc />
    public partial class AddEquipmentManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Implements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Manufacturer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Implements", x => x.Id);
                    table.UniqueConstraint("AK_Implements_Id_PropertyId", x => new { x.Id, x.PropertyId });
                    table.CheckConstraint("CK_Implements_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_Implements_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tractors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Manufacturer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ManufacturingYear = table.Column<int>(type: "int", nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    CurrentHourMeter = table.Column<decimal>(type: "decimal(12,1)", precision: 12, scale: 1, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tractors", x => x.Id);
                    table.UniqueConstraint("AK_Tractors_Id_PropertyId", x => new { x.Id, x.PropertyId });
                    table.CheckConstraint("CK_Tractors_CurrentHourMeter", "[CurrentHourMeter] >= 0");
                    table.CheckConstraint("CK_Tractors_ManufacturingYear", "[ManufacturingYear] BETWEEN 1900 AND 2100");
                    table.CheckConstraint("CK_Tractors_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_Tractors_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EquipmentMaintenances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaintenanceType = table.Column<int>(type: "int", nullable: false),
                    MaintainedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    HourMeter = table.Column<decimal>(type: "decimal(12,1)", precision: 12, scale: 1, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    TractorId = table.Column<int>(type: "int", nullable: true),
                    ImplementId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentMaintenances", x => x.Id);
                    table.CheckConstraint("CK_EquipmentMaintenances_Cost", "[Cost] IS NULL OR [Cost] >= 0");
                    table.CheckConstraint("CK_EquipmentMaintenances_ExactlyOneEquipment", "([TractorId] IS NULL AND [ImplementId] IS NOT NULL) OR ([TractorId] IS NOT NULL AND [ImplementId] IS NULL)");
                    table.CheckConstraint("CK_EquipmentMaintenances_HourMeter", "[HourMeter] IS NULL OR [HourMeter] >= 0");
                    table.CheckConstraint("CK_EquipmentMaintenances_HourMeterRequiresTractor", "[HourMeter] IS NULL OR [TractorId] IS NOT NULL");
                    table.CheckConstraint("CK_EquipmentMaintenances_Type", "[MaintenanceType] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_EquipmentMaintenances_Implements_ImplementId_PropertyId",
                        columns: x => new { x.ImplementId, x.PropertyId },
                        principalTable: "Implements",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EquipmentMaintenances_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EquipmentMaintenances_Tractors_TractorId_PropertyId",
                        columns: x => new { x.TractorId, x.PropertyId },
                        principalTable: "Tractors",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TractorImplementAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    TractorId = table.Column<int>(type: "int", nullable: false),
                    ImplementId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TractorImplementAssignments", x => x.Id);
                    table.CheckConstraint("CK_TractorImplementAssignments_EndAfterStart", "[EndedAt] IS NULL OR [EndedAt] >= [StartedAt]");
                    table.ForeignKey(
                        name: "FK_TractorImplementAssignments_Implements_ImplementId_PropertyId",
                        columns: x => new { x.ImplementId, x.PropertyId },
                        principalTable: "Implements",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TractorImplementAssignments_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TractorImplementAssignments_Tractors_TractorId_PropertyId",
                        columns: x => new { x.TractorId, x.PropertyId },
                        principalTable: "Tractors",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMaintenances_ImplementId_PropertyId",
                table: "EquipmentMaintenances",
                columns: new[] { "ImplementId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMaintenances_PropertyId_MaintainedOn",
                table: "EquipmentMaintenances",
                columns: new[] { "PropertyId", "MaintainedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentMaintenances_TractorId_PropertyId",
                table: "EquipmentMaintenances",
                columns: new[] { "TractorId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_Implements_PropertyId_SerialNumber",
                table: "Implements",
                columns: new[] { "PropertyId", "SerialNumber" },
                unique: true,
                filter: "[SerialNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TractorImplementAssignments_ActiveImplement",
                table: "TractorImplementAssignments",
                column: "ImplementId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TractorImplementAssignments_ImplementId_PropertyId",
                table: "TractorImplementAssignments",
                columns: new[] { "ImplementId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_TractorImplementAssignments_PropertyId",
                table: "TractorImplementAssignments",
                column: "PropertyId");

            migrationBuilder.CreateIndex(
                name: "IX_TractorImplementAssignments_TractorId_PropertyId",
                table: "TractorImplementAssignments",
                columns: new[] { "TractorId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_Tractors_PropertyId_SerialNumber",
                table: "Tractors",
                columns: new[] { "PropertyId", "SerialNumber" },
                unique: true,
                filter: "[SerialNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EquipmentMaintenances");

            migrationBuilder.DropTable(
                name: "TractorImplementAssignments");

            migrationBuilder.DropTable(
                name: "Implements");

            migrationBuilder.DropTable(
                name: "Tractors");
        }
    }
}
