using System.ComponentModel.DataAnnotations;
using AgroVisionHub.Services.Geospatial;

namespace AgroVisionHub.ViewModels;

public sealed class FieldIndexViewModel
{
    public int? PropertyId { get; set; }

    [StringLength(100)]
    public string? CropType { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<string> CropTypes { get; set; } = [];

    public IReadOnlyList<FieldListItemViewModel> Fields { get; set; } = [];
}

public sealed class PropertyOptionViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;
}

public sealed class FieldListItemViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public string CropType { get; init; } = string.Empty;

    public decimal AreaHectares { get; init; }

    public string? SoilType { get; init; }

    public DateOnly? PlantingDate { get; init; }

    public DateOnly? ExpectedHarvestDate { get; init; }
}

public abstract class FieldFormViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma propriedade.")]
    [Display(Name = "Propriedade")]
    public int PropertyId { get; set; }

    [Required(ErrorMessage = "Informe o nome do talhão.")]
    [StringLength(150, ErrorMessage = "O nome deve ter até 150 caracteres.")]
    [Display(Name = "Nome do talhão")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o código do talhão.")]
    [StringLength(50, ErrorMessage = "O código deve ter até 50 caracteres.")]
    [Display(Name = "Código")]
    public string Code { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "A descrição deve ter até 2000 caracteres.")]
    [Display(Name = "Descrição")]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99",
        ErrorMessage = "A área deve ser maior que zero.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Área (hectares)")]
    public decimal AreaHectares { get; set; }

    [Required(ErrorMessage = "Informe a cultura ou o estado de uso do talhão.")]
    [StringLength(100, ErrorMessage = "A cultura deve ter até 100 caracteres.")]
    [Display(Name = "Cultura")]
    public string CropType { get; set; } = string.Empty;

    [StringLength(100, ErrorMessage = "O tipo de solo deve ter até 100 caracteres.")]
    [Display(Name = "Tipo de solo")]
    public string? SoilType { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Data de plantio")]
    public DateOnly? PlantingDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Previsão de colheita")]
    public DateOnly? ExpectedHarvestDate { get; set; }

    [Range(typeof(decimal), "-90", "90",
        ErrorMessage = "A latitude deve estar entre -90 e 90.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Latitude do centro")]
    public decimal? Latitude { get; set; }

    [Range(typeof(decimal), "-180", "180",
        ErrorMessage = "A longitude deve estar entre -180 e 180.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Longitude do centro")]
    public decimal? Longitude { get; set; }

    [StringLength(GeoJsonPolygonValidator.MaximumJsonLength,
        ErrorMessage = "O GeoJSON excede o tamanho máximo permitido.")]
    [Display(Name = "Limite do talhão (GeoJSON Polygon)")]
    public string? BoundaryCoordinates { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Latitude.HasValue != Longitude.HasValue)
        {
            yield return new ValidationResult(
                "Informe latitude e longitude juntas ou deixe ambas em branco.",
                [nameof(Latitude), nameof(Longitude)]);
        }

        if (PlantingDate.HasValue
            && ExpectedHarvestDate.HasValue
            && ExpectedHarvestDate < PlantingDate)
        {
            yield return new ValidationResult(
                "A previsão de colheita não pode ser anterior ao plantio.",
                [nameof(ExpectedHarvestDate)]);
        }

        if (!GeoJsonPolygonValidator.TryValidate(BoundaryCoordinates, out var geoJsonError))
        {
            yield return new ValidationResult(
                geoJsonError,
                [nameof(BoundaryCoordinates)]);
        }
    }
}

public sealed class FieldCreateViewModel : FieldFormViewModel
{
}

public sealed class FieldEditViewModel : FieldFormViewModel
{
    [Required]
    public int Id { get; set; }
}

public sealed class FieldDetailsViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public int PropertyId { get; init; }

    public decimal AreaHectares { get; init; }

    public string CropType { get; init; } = string.Empty;

    public string? SoilType { get; init; }

    public DateOnly? PlantingDate { get; init; }

    public DateOnly? ExpectedHarvestDate { get; init; }

    public decimal? Latitude { get; init; }

    public decimal? Longitude { get; init; }

    public string? BoundaryCoordinates { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public IReadOnlyList<AgriculturalOperationDashboardItemViewModel> RecentOperations { get; set; } = [];
}

public sealed class FieldDeleteViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;
}

public sealed class CropCountViewModel
{
    public string CropType { get; init; } = string.Empty;

    public int Count { get; init; }
}

public sealed class PropertyFieldCountViewModel
{
    public string PropertyName { get; init; } = string.Empty;

    public int FieldCount { get; init; }
}
