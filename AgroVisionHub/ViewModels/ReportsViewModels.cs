using System.ComponentModel.DataAnnotations;
using AgroVisionHub.Models.Entities;

namespace AgroVisionHub.ViewModels;

public sealed class AgriculturalOperationsReportViewModel
{
    public int? PropertyId { get; set; }

    public int? FieldId { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? StartDate { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? EndDate { get; set; }

    public bool RecordLimitExceeded { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<FieldOptionViewModel> Fields { get; set; } = [];

    public IReadOnlyList<AgriculturalOperationReportItemViewModel> Operations { get; set; } = [];
}

public sealed class AgriculturalOperationReportItemViewModel
{
    public int Id { get; init; }

    public DateOnly OperationDate { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public string FieldName { get; init; } = string.Empty;

    public string ProductName { get; init; } = string.Empty;

    public string UnitOfMeasure { get; init; } = string.Empty;

    public string LotNumber { get; init; } = string.Empty;

    public decimal QuantityUsed { get; init; }

    public decimal AreaTreatedHectares { get; init; }

    public decimal? DosePerHectare { get; init; }

    public string? TractorName { get; init; }

    public string? ImplementName { get; init; }

    public string OperatorName { get; init; } = string.Empty;

    public AgriculturalOperationStatus Status { get; init; }

    public string? Notes { get; init; }
}
