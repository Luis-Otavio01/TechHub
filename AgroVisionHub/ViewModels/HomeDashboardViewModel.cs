using AgroVisionHub.Models.Entities;

namespace AgroVisionHub.ViewModels;

public sealed class HomeDashboardViewModel
{
    public int PropertyCount { get; init; }

    public int FieldCount { get; init; }

    public decimal TotalFieldAreaHectares { get; init; }

    public IReadOnlyList<CropCountViewModel> FieldsByCrop { get; init; } = [];

    public IReadOnlyList<PropertyFieldCountViewModel> FieldsByProperty { get; init; } = [];

    public int TractorCount { get; init; }

    public int ImplementCount { get; init; }

    public int ActiveEquipmentCount { get; init; }

    public int EquipmentUnderMaintenanceCount { get; init; }

    public int AgriculturalProductCount { get; init; }

    public int StockLotsWithBalanceCount { get; init; }

    public int LowStockLotCount { get; init; }

    public int NearExpiryStockLotCount { get; init; }

    public int ConfirmedAgriculturalOperationCount { get; init; }

    public decimal TreatedAreaHectares { get; init; }

    public IReadOnlyList<AgriculturalOperationDashboardItemViewModel> RecentOperations { get; init; } = [];

    public IReadOnlyList<PropertyOperationSummaryViewModel> OperationsByProperty { get; init; } = [];

    public int DroneCount { get; init; }

    public int AvailableDroneCount { get; init; }

    public int OpenFieldAlertCount { get; init; }

    public int AssignedFieldAlertCount { get; init; }

    public IReadOnlyList<FieldAlertDashboardItemViewModel> RecentFieldAlerts { get; init; } = [];
}
