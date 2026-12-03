using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgroVisionHub.Migrations
{
    /// <inheritdoc />
    public partial class AddDroneAlertWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Drones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Manufacturer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Drones", x => x.Id);
                    table.UniqueConstraint("AK_Drones_Id_PropertyId_OwnerUserId", x => new { x.Id, x.PropertyId, x.OwnerUserId });
                    table.CheckConstraint("CK_Drones_Status", "[Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_Drones_Properties_PropertyId_OwnerUserId",
                        columns: x => new { x.PropertyId, x.OwnerUserId },
                        principalTable: "Properties",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FieldAlerts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Severity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ReportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    FieldId = table.Column<int>(type: "int", nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldAlerts", x => x.Id);
                    table.UniqueConstraint("AK_FieldAlerts_Id_PropertyId_OwnerUserId", x => new { x.Id, x.PropertyId, x.OwnerUserId });
                    table.CheckConstraint("CK_FieldAlerts_Category", "[Category] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_FieldAlerts_Severity", "[Severity] BETWEEN 1 AND 3");
                    table.CheckConstraint("CK_FieldAlerts_Status", "([Status] IN (1, 2) AND [ResolvedAt] IS NULL) OR ([Status] = 3 AND [ResolvedAt] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_FieldAlerts_Fields_FieldId_PropertyId",
                        columns: x => new { x.FieldId, x.PropertyId },
                        principalTable: "Fields",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FieldAlerts_Properties_PropertyId_OwnerUserId",
                        columns: x => new { x.PropertyId, x.OwnerUserId },
                        principalTable: "Properties",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DroneAlertAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FieldAlertId = table.Column<int>(type: "int", nullable: false),
                    DroneId = table.Column<int>(type: "int", nullable: false),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    OperatorNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DroneAlertAssignments", x => x.Id);
                    table.CheckConstraint("CK_DroneAlertAssignments_CompletedAfterAssigned", "[CompletedAt] IS NULL OR [CompletedAt] >= [AssignedAt]");
                    table.ForeignKey(
                        name: "FK_DroneAlertAssignments_Drones_DroneId_PropertyId_OwnerUserId",
                        columns: x => new { x.DroneId, x.PropertyId, x.OwnerUserId },
                        principalTable: "Drones",
                        principalColumns: new[] { "Id", "PropertyId", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DroneAlertAssignments_FieldAlerts_FieldAlertId_PropertyId_OwnerUserId",
                        columns: x => new { x.FieldAlertId, x.PropertyId, x.OwnerUserId },
                        principalTable: "FieldAlerts",
                        principalColumns: new[] { "Id", "PropertyId", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DroneAlertAssignments_Properties_PropertyId_OwnerUserId",
                        columns: x => new { x.PropertyId, x.OwnerUserId },
                        principalTable: "Properties",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DroneAlertAssignments_ActiveDrone",
                table: "DroneAlertAssignments",
                columns: new[] { "DroneId", "PropertyId", "OwnerUserId" },
                unique: true,
                filter: "[CompletedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DroneAlertAssignments_FieldAlertId",
                table: "DroneAlertAssignments",
                column: "FieldAlertId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DroneAlertAssignments_FieldAlertId_PropertyId_OwnerUserId",
                table: "DroneAlertAssignments",
                columns: new[] { "FieldAlertId", "PropertyId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_DroneAlertAssignments_PropertyId_OwnerUserId",
                table: "DroneAlertAssignments",
                columns: new[] { "PropertyId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Drones_PropertyId_OwnerUserId",
                table: "Drones",
                columns: new[] { "PropertyId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Drones_PropertyId_SerialNumber",
                table: "Drones",
                columns: new[] { "PropertyId", "SerialNumber" },
                unique: true,
                filter: "[SerialNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FieldAlerts_FieldId_PropertyId",
                table: "FieldAlerts",
                columns: new[] { "FieldId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_FieldAlerts_OwnerUserId_Status_ReportedAt",
                table: "FieldAlerts",
                columns: new[] { "OwnerUserId", "Status", "ReportedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_FieldAlerts_PropertyId_OwnerUserId",
                table: "FieldAlerts",
                columns: new[] { "PropertyId", "OwnerUserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DroneAlertAssignments");

            migrationBuilder.DropTable(
                name: "Drones");

            migrationBuilder.DropTable(
                name: "FieldAlerts");
        }
    }
}
