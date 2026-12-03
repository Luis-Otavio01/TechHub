using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgroVisionHub.Migrations
{
    /// <inheritdoc />
    // Migração dos módulos de produtos agrícolas, estoque e operações.
    public partial class AddAgricultureManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Properties_Id_OwnerUserId",
                table: "Properties",
                columns: new[] { "Id", "OwnerUserId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Fields_Id_PropertyId",
                table: "Fields",
                columns: new[] { "Id", "PropertyId" });

            migrationBuilder.CreateTable(
                name: "AgriculturalProducts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Manufacturer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    UnitOfMeasure = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ActiveIngredient = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgriculturalProducts", x => x.Id);
                    table.UniqueConstraint("AK_AgriculturalProducts_Id_OwnerUserId", x => new { x.Id, x.OwnerUserId });
                    table.CheckConstraint("CK_AgriculturalProducts_Category", "[Category] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_AgriculturalProducts_AspNetUsers_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockLots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LotNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AvailableQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    MinimumQuantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    StorageLocation = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockLots", x => x.Id);
                    table.UniqueConstraint("AK_StockLots_Id_ProductId_PropertyId_OwnerUserId", x => new { x.Id, x.ProductId, x.PropertyId, x.OwnerUserId });
                    table.CheckConstraint("CK_StockLots_AvailableQuantity", "[AvailableQuantity] >= 0");
                    table.CheckConstraint("CK_StockLots_MinimumQuantity", "[MinimumQuantity] >= 0");
                    table.ForeignKey(
                        name: "FK_StockLots_AgriculturalProducts_ProductId_OwnerUserId",
                        columns: x => new { x.ProductId, x.OwnerUserId },
                        principalTable: "AgriculturalProducts",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockLots_Properties_PropertyId_OwnerUserId",
                        columns: x => new { x.PropertyId, x.OwnerUserId },
                        principalTable: "Properties",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AgriculturalOperations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Status = table.Column<int>(type: "int", nullable: false),
                    OperationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OperatorName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    QuantityUsed = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    AreaTreatedHectares = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    DosePerHectare = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    FieldId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    StockLotId = table.Column<int>(type: "int", nullable: false),
                    TractorId = table.Column<int>(type: "int", nullable: true),
                    ImplementId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgriculturalOperations", x => x.Id);
                    table.UniqueConstraint("AK_AgriculturalOperations_Id_OwnerUserId", x => new { x.Id, x.OwnerUserId });
                    table.CheckConstraint("CK_AgriculturalOperations_Dose", "[DosePerHectare] IS NULL OR [DosePerHectare] > 0");
                    table.CheckConstraint("CK_AgriculturalOperations_Quantity", "[QuantityUsed] > 0");
                    table.CheckConstraint("CK_AgriculturalOperations_Status", "([Status] = 1 AND [ConfirmedAt] IS NULL) OR ([Status] = 2 AND [ConfirmedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_AgriculturalOperations_TreatedArea", "[AreaTreatedHectares] > 0");
                    table.ForeignKey(
                        name: "FK_AgriculturalOperations_AgriculturalProducts_ProductId_OwnerUserId",
                        columns: x => new { x.ProductId, x.OwnerUserId },
                        principalTable: "AgriculturalProducts",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgriculturalOperations_Fields_FieldId_PropertyId",
                        columns: x => new { x.FieldId, x.PropertyId },
                        principalTable: "Fields",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgriculturalOperations_Implements_ImplementId_PropertyId",
                        columns: x => new { x.ImplementId, x.PropertyId },
                        principalTable: "Implements",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgriculturalOperations_Properties_PropertyId_OwnerUserId",
                        columns: x => new { x.PropertyId, x.OwnerUserId },
                        principalTable: "Properties",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgriculturalOperations_StockLots_StockLotId_ProductId_PropertyId_OwnerUserId",
                        columns: x => new { x.StockLotId, x.ProductId, x.PropertyId, x.OwnerUserId },
                        principalTable: "StockLots",
                        principalColumns: new[] { "Id", "ProductId", "PropertyId", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AgriculturalOperations_Tractors_TractorId_PropertyId",
                        columns: x => new { x.TractorId, x.PropertyId },
                        principalTable: "Tractors",
                        principalColumns: new[] { "Id", "PropertyId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockMovements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<int>(type: "int", nullable: false),
                    QuantityChange = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    StockLotId = table.Column<int>(type: "int", nullable: false),
                    OperationId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockMovements", x => x.Id);
                    table.CheckConstraint("CK_StockMovements_BalanceAfter", "[BalanceAfter] >= 0");
                    table.CheckConstraint("CK_StockMovements_TypeAndQuantity", "([Type] = 1 AND [QuantityChange] > 0) OR ([Type] = 2 AND [QuantityChange] < 0) OR ([Type] = 3 AND [QuantityChange] <> 0)");
                    table.ForeignKey(
                        name: "FK_StockMovements_AgriculturalOperations_OperationId_OwnerUserId",
                        columns: x => new { x.OperationId, x.OwnerUserId },
                        principalTable: "AgriculturalOperations",
                        principalColumns: new[] { "Id", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockMovements_StockLots_StockLotId_ProductId_PropertyId_OwnerUserId",
                        columns: x => new { x.StockLotId, x.ProductId, x.PropertyId, x.OwnerUserId },
                        principalTable: "StockLots",
                        principalColumns: new[] { "Id", "ProductId", "PropertyId", "OwnerUserId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_FieldId_OperationDate",
                table: "AgriculturalOperations",
                columns: new[] { "FieldId", "OperationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_FieldId_PropertyId",
                table: "AgriculturalOperations",
                columns: new[] { "FieldId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_ImplementId_PropertyId",
                table: "AgriculturalOperations",
                columns: new[] { "ImplementId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_OwnerUserId_OperationDate",
                table: "AgriculturalOperations",
                columns: new[] { "OwnerUserId", "OperationDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_ProductId_OwnerUserId",
                table: "AgriculturalOperations",
                columns: new[] { "ProductId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_PropertyId_OwnerUserId",
                table: "AgriculturalOperations",
                columns: new[] { "PropertyId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_StockLotId_ProductId_PropertyId_OwnerUserId",
                table: "AgriculturalOperations",
                columns: new[] { "StockLotId", "ProductId", "PropertyId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalOperations_TractorId_PropertyId",
                table: "AgriculturalOperations",
                columns: new[] { "TractorId", "PropertyId" });

            migrationBuilder.CreateIndex(
                name: "IX_AgriculturalProducts_OwnerUserId_Name",
                table: "AgriculturalProducts",
                columns: new[] { "OwnerUserId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_StockLots_OwnerUserId_ExpiresOn",
                table: "StockLots",
                columns: new[] { "OwnerUserId", "ExpiresOn" });

            migrationBuilder.CreateIndex(
                name: "IX_StockLots_ProductId_OwnerUserId",
                table: "StockLots",
                columns: new[] { "ProductId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockLots_PropertyId_OwnerUserId",
                table: "StockLots",
                columns: new[] { "PropertyId", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockLots_PropertyId_ProductId_LotNumber",
                table: "StockLots",
                columns: new[] { "PropertyId", "ProductId", "LotNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_OperationId",
                table: "StockMovements",
                column: "OperationId",
                unique: true,
                filter: "[OperationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_OperationId_OwnerUserId",
                table: "StockMovements",
                columns: new[] { "OperationId", "OwnerUserId" },
                unique: true,
                filter: "[OperationId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_StockLotId_OccurredAt",
                table: "StockMovements",
                columns: new[] { "StockLotId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_StockLotId_ProductId_PropertyId_OwnerUserId",
                table: "StockMovements",
                columns: new[] { "StockLotId", "ProductId", "PropertyId", "OwnerUserId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StockMovements");

            migrationBuilder.DropTable(
                name: "AgriculturalOperations");

            migrationBuilder.DropTable(
                name: "StockLots");

            migrationBuilder.DropTable(
                name: "AgriculturalProducts");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Properties_Id_OwnerUserId",
                table: "Properties");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Fields_Id_PropertyId",
                table: "Fields");
        }
    }
}
