using System.ComponentModel.DataAnnotations;
using AgroVisionHub.Models.Entities;

namespace AgroVisionHub.ViewModels;

public sealed class TractorIndexViewModel
{
    public int? PropertyId { get; set; }

    [StringLength(100)]
    public string? Manufacturer { get; set; }

    public EquipmentStatus? Status { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<string> Manufacturers { get; set; } = [];

    public IReadOnlyList<TractorListItemViewModel> Tractors { get; set; } = [];
}

public sealed class TractorListItemViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public string? Model { get; init; }

    public int ManufacturingYear { get; init; }

    public string? SerialNumber { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public decimal CurrentHourMeter { get; init; }

    public EquipmentStatus Status { get; init; }
}

public abstract class TractorFormViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma propriedade.")]
    [Display(Name = "Propriedade")]
    public int PropertyId { get; set; }

    [Required(ErrorMessage = "Informe a identificação do trator.")]
    [StringLength(150, ErrorMessage = "A identificação deve ter até 150 caracteres.")]
    [Display(Name = "Identificação")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Fabricante")]
    public string? Manufacturer { get; set; }

    [StringLength(100)]
    [Display(Name = "Modelo")]
    public string? Model { get; set; }

    [Range(1900, 2100, ErrorMessage = "Informe um ano de fabricação válido.")]
    [Display(Name = "Ano de fabricação")]
    public int ManufacturingYear { get; set; } = DateTime.UtcNow.Year;

    [StringLength(100)]
    [Display(Name = "Número de série")]
    public string? SerialNumber { get; set; }

    [Range(typeof(decimal), "0", "99999999999.9",
        ErrorMessage = "O horímetro deve ser zero ou maior.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Horímetro atual")]
    public decimal CurrentHourMeter { get; set; }

    [EnumDataType(typeof(EquipmentStatus), ErrorMessage = "Selecione um status válido.")]
    [Display(Name = "Status")]
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Active;

    [StringLength(2000)]
    [Display(Name = "Observações")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ManufacturingYear > DateTime.UtcNow.Year)
        {
            yield return new ValidationResult(
                "O ano de fabricação não pode estar no futuro.",
                [nameof(ManufacturingYear)]);
        }

        if (!Enum.IsDefined(Status))
        {
            yield return new ValidationResult(
                "Selecione um status válido.",
                [nameof(Status)]);
        }
    }
}

public sealed class TractorCreateViewModel : TractorFormViewModel
{
}

public sealed class TractorEditViewModel : TractorFormViewModel
{
    [Required]
    public int Id { get; set; }
}

public sealed class TractorDetailsViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public string? Model { get; init; }

    public int ManufacturingYear { get; init; }

    public string? SerialNumber { get; init; }

    public int PropertyId { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public decimal CurrentHourMeter { get; init; }

    public EquipmentStatus Status { get; init; }

    public string? Notes { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    public IReadOnlyList<EquipmentAssignmentHistoryViewModel> Assignments { get; set; } = [];

    public IReadOnlyList<EquipmentMaintenanceListItemViewModel> Maintenances { get; set; } = [];
}

public sealed class TractorDeleteViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public bool HasHistory { get; init; }
}

public sealed class ImplementIndexViewModel
{
    public int? PropertyId { get; set; }

    [StringLength(100)]
    public string? Manufacturer { get; set; }

    public EquipmentStatus? Status { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<string> Manufacturers { get; set; } = [];

    public IReadOnlyList<ImplementListItemViewModel> Implements { get; set; } = [];
}

public sealed class ImplementListItemViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public string? Model { get; init; }

    public string? SerialNumber { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public EquipmentStatus Status { get; init; }

    public bool IsAssigned { get; init; }
}

public abstract class ImplementFormViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma propriedade.")]
    [Display(Name = "Propriedade")]
    public int PropertyId { get; set; }

    [Required(ErrorMessage = "Informe o nome do implemento.")]
    [StringLength(150)]
    [Display(Name = "Identificação")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a categoria.")]
    [StringLength(100)]
    [Display(Name = "Categoria")]
    public string Category { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Fabricante")]
    public string? Manufacturer { get; set; }

    [StringLength(100)]
    [Display(Name = "Modelo")]
    public string? Model { get; set; }

    [StringLength(100)]
    [Display(Name = "Número de série")]
    public string? SerialNumber { get; set; }

    [EnumDataType(typeof(EquipmentStatus), ErrorMessage = "Selecione um status válido.")]
    [Display(Name = "Status")]
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Active;

    [StringLength(2000)]
    [Display(Name = "Observações")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Status))
        {
            yield return new ValidationResult(
                "Selecione um status válido.",
                [nameof(Status)]);
        }
    }
}

public sealed class ImplementCreateViewModel : ImplementFormViewModel
{
}

public sealed class ImplementEditViewModel : ImplementFormViewModel
{
    [Required]
    public int Id { get; set; }
}

public sealed class ImplementDetailsViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public string? Model { get; init; }

    public string? SerialNumber { get; init; }

    public int PropertyId { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public EquipmentStatus Status { get; init; }

    public string? Notes { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? UpdatedAt { get; init; }

    public IReadOnlyList<EquipmentAssignmentHistoryViewModel> Assignments { get; set; } = [];

    public IReadOnlyList<EquipmentMaintenanceListItemViewModel> Maintenances { get; set; } = [];
}

public sealed class ImplementDeleteViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public bool HasHistory { get; init; }
}

public sealed class EquipmentAssignmentCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um trator.")]
    [Display(Name = "Trator")]
    public int TractorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um implemento.")]
    [Display(Name = "Implemento")]
    public int ImplementId { get; set; }

    [StringLength(1000)]
    [Display(Name = "Observações")]
    public string? Notes { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<EquipmentOptionViewModel> Tractors { get; set; } = [];

    public IReadOnlyList<EquipmentOptionViewModel> Implements { get; set; } = [];
}

public sealed class EquipmentOptionViewModel
{
    public int Id { get; init; }

    public EquipmentKind Kind { get; init; }

    public int PropertyId { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;
}

public sealed class EquipmentAssignmentHistoryViewModel
{
    public int Id { get; init; }

    public int OtherEquipmentId { get; init; }

    public string OtherEquipmentName { get; init; } = string.Empty;

    public DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? EndedAt { get; init; }

    public string? Notes { get; init; }
}

public sealed class EquipmentMaintenanceIndexViewModel
{
    public int? PropertyId { get; set; }

    public EquipmentKind? EquipmentKind { get; set; }

    public EquipmentMaintenanceType? MaintenanceType { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<EquipmentMaintenanceListItemViewModel> Maintenances { get; set; } = [];
}

public sealed class EquipmentMaintenanceCreateViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma propriedade.")]
    [Display(Name = "Propriedade")]
    public int PropertyId { get; set; }

    [Required(ErrorMessage = "Selecione um equipamento.")]
    [Display(Name = "Equipamento")]
    public string SelectedEquipment { get; set; } = string.Empty;

    [EnumDataType(typeof(EquipmentMaintenanceType), ErrorMessage = "Selecione o tipo de manutenção.")]
    [Display(Name = "Tipo de manutenção")]
    public EquipmentMaintenanceType MaintenanceType { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Data da manutenção")]
    public DateOnly MaintainedOn { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Descreva o serviço realizado.")]
    [StringLength(2000)]
    [Display(Name = "Serviço realizado")]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "9999999999999999.99",
        ErrorMessage = "O custo não pode ser negativo.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Custo")]
    public decimal? Cost { get; set; }

    [Range(typeof(decimal), "0", "99999999999.9",
        ErrorMessage = "O horímetro não pode ser negativo.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Horímetro no serviço")]
    public decimal? HourMeter { get; set; }

    [StringLength(2000)]
    [Display(Name = "Observações")]
    public string? Notes { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<EquipmentOptionViewModel> EquipmentOptions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(MaintenanceType))
        {
            yield return new ValidationResult(
                "Selecione um tipo de manutenção válido.",
                [nameof(MaintenanceType)]);
        }

        if (MaintainedOn == default)
        {
            yield return new ValidationResult(
                "Informe a data da manutenção.",
                [nameof(MaintainedOn)]);
        }

    }
}

public sealed class EquipmentMaintenanceListItemViewModel
{
    public int Id { get; init; }

    public EquipmentKind EquipmentKind { get; init; }

    public int EquipmentId { get; init; }

    public string EquipmentName { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public EquipmentMaintenanceType MaintenanceType { get; init; }

    public DateOnly MaintainedOn { get; init; }

    public string Description { get; init; } = string.Empty;

    public decimal? Cost { get; init; }

    public decimal? HourMeter { get; init; }
}

public sealed class EquipmentMaintenanceDetailsViewModel
{
    public int Id { get; init; }

    public EquipmentKind EquipmentKind { get; init; }

    public int EquipmentId { get; init; }

    public string EquipmentName { get; init; } = string.Empty;

    public int PropertyId { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public EquipmentMaintenanceType MaintenanceType { get; init; }

    public DateOnly MaintainedOn { get; init; }

    public string Description { get; init; } = string.Empty;

    public decimal? Cost { get; init; }

    public decimal? HourMeter { get; init; }

    public string? Notes { get; init; }
}

public sealed class EquipmentMaintenanceHistoryViewModel
{
    public EquipmentKind EquipmentKind { get; init; }

    public int EquipmentId { get; init; }

    public int PropertyId { get; init; }

    public string EquipmentName { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public IReadOnlyList<EquipmentMaintenanceListItemViewModel> Maintenances { get; init; } = [];
}
