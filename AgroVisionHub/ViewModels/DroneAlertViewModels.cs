using System.ComponentModel.DataAnnotations;
using AgroVisionHub.Models.Entities;

namespace AgroVisionHub.ViewModels;

public sealed class DroneIndexViewModel
{
    public int? PropertyId { get; set; }

    public EquipmentStatus? Status { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<DroneListItemViewModel> Drones { get; set; } = [];
}

public sealed class DroneListItemViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public string? Model { get; init; }

    public string? SerialNumber { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public EquipmentStatus Status { get; init; }

    public string StatusLabel => Status switch
    {
        EquipmentStatus.Active => "Disponível",
        EquipmentStatus.UnderMaintenance => "Em manutenção",
        EquipmentStatus.Inactive => "Inativo",
        EquipmentStatus.Retired => "Baixado",
        _ => "Indefinido"
    };

    public bool HasOpenAssignment { get; init; }
}

public sealed class DroneCreateViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma propriedade sua.")]
    [Display(Name = "Propriedade")]
    public int PropertyId { get; set; }

    [Required(ErrorMessage = "Informe a identificação do drone.")]
    [StringLength(150)]
    [Display(Name = "Identificação")]
    public string Name { get; set; } = string.Empty;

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

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Status))
        {
            yield return new ValidationResult("Selecione um status válido.", [nameof(Status)]);
        }
    }
}

public sealed class DroneEditViewModel : IValidatableObject
{
    public string PropertyName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a identificação do drone.")]
    [StringLength(150)]
    [Display(Name = "Identificação")]
    public string Name { get; set; } = string.Empty;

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
            yield return new ValidationResult("Selecione um status válido.", [nameof(Status)]);
        }
    }
}

public sealed class FieldAlertIndexViewModel
{
    public FieldAlertStatus? Status { get; set; }

    public int OpenCount { get; set; }

    public int AssignedCount { get; set; }

    public int ResolvedCount { get; set; }

    public IReadOnlyList<FieldAlertListItemViewModel> Alerts { get; set; } = [];
}

public class FieldAlertListItemViewModel
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public string FieldName { get; init; } = string.Empty;

    public FieldAlertCategory Category { get; init; }

    public FieldAlertSeverity Severity { get; init; }

    public FieldAlertStatus Status { get; init; }

    public DateTimeOffset ReportedAt { get; init; }

    public string? DroneName { get; init; }

    public string CategoryLabel => Category switch
    {
        FieldAlertCategory.PestObservation => "Pragas/insetos",
        FieldAlertCategory.DiseaseObservation => "Sinais de doença",
        FieldAlertCategory.WaterStressObservation => "Estresse hídrico",
        FieldAlertCategory.CropDamage => "Danos",
        FieldAlertCategory.Other => "Outra observação",
        _ => "Não informado"
    };

    public string SeverityLabel => Severity switch
    {
        FieldAlertSeverity.Low => "Baixa",
        FieldAlertSeverity.Medium => "Média",
        FieldAlertSeverity.High => "Alta",
        _ => "Não informada"
    };

    public string StatusLabel => Status switch
    {
        FieldAlertStatus.Open => "Aberto",
        FieldAlertStatus.Assigned => "Vistoria atribuída",
        FieldAlertStatus.Resolved => "Resolvido",
        _ => "Indefinido"
    };
}

public sealed class FieldAlertCreateViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um talhão da propriedade.")]
    [Display(Name = "Talhão")]
    public int FieldId { get; set; }

    [Required(ErrorMessage = "Informe um título para o alerta.")]
    [StringLength(150)]
    [Display(Name = "Resumo da observação")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descreva a ocorrência observada.")]
    [StringLength(2000)]
    [Display(Name = "Descrição")]
    public string Description { get; set; } = string.Empty;

    [EnumDataType(typeof(FieldAlertCategory), ErrorMessage = "Selecione uma categoria válida.")]
    [Display(Name = "Tipo de observação")]
    public FieldAlertCategory Category { get; set; }

    [EnumDataType(typeof(FieldAlertSeverity), ErrorMessage = "Selecione a prioridade.")]
    [Display(Name = "Prioridade informada")]
    public FieldAlertSeverity Severity { get; set; } = FieldAlertSeverity.Medium;

    public IReadOnlyList<FieldOptionViewModel> Fields { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Category))
        {
            yield return new ValidationResult(
                "Selecione uma categoria válida.",
                [nameof(Category)]);
        }

        if (!Enum.IsDefined(Severity))
        {
            yield return new ValidationResult(
                "Selecione uma prioridade válida.",
                [nameof(Severity)]);
        }
    }
}

public sealed class DroneDispatchCreateViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um drone disponível.")]
    [Display(Name = "Drone")]
    public int DroneId { get; set; }
}

public sealed class DroneOptionViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public string? Model { get; init; }
}

public sealed class FieldAlertDetailsViewModel : FieldAlertListItemViewModel
{
    public string Description { get; init; } = string.Empty;

    public int PropertyId { get; init; }

    public int FieldId { get; init; }

    public DateTimeOffset? ResolvedAt { get; init; }

    public DateTimeOffset? AssignedAt { get; init; }

    public DateTimeOffset? MissionCompletedAt { get; init; }

    public string? OperatorNotes { get; init; }

    public IReadOnlyList<DroneOptionViewModel> AvailableDrones { get; set; } = [];

    public string? ActionError { get; set; }
}

public sealed class FieldAlertDashboardItemViewModel
{
    public int Id { get; init; }

    public string Title { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public string FieldName { get; init; } = string.Empty;

    public FieldAlertSeverity Severity { get; init; }

    public FieldAlertStatus Status { get; init; }

    public DateTimeOffset ReportedAt { get; init; }

    public string SeverityLabel => Severity switch
    {
        FieldAlertSeverity.Low => "Baixa",
        FieldAlertSeverity.Medium => "Média",
        FieldAlertSeverity.High => "Alta",
        _ => "Não informada"
    };

    public string StatusLabel => Status switch
    {
        FieldAlertStatus.Open => "Aberto",
        FieldAlertStatus.Assigned => "Vistoria atribuída",
        FieldAlertStatus.Resolved => "Resolvido",
        _ => "Indefinido"
    };
}
