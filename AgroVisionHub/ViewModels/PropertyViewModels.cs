using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.ViewModels;

public sealed class PropertyIndexViewModel
{
    [StringLength(100, ErrorMessage = "A pesquisa deve ter até 100 caracteres.")]
    [Display(Name = "Pesquisar por nome ou cidade")]
    public string? Search { get; set; }

    public IReadOnlyList<PropertyListItemViewModel> Properties { get; set; } = [];
}

public sealed class PropertyListItemViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string State { get; init; } = string.Empty;

    public decimal TotalAreaHectares { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}

public abstract class PropertyFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Informe o nome da propriedade.")]
    [StringLength(150, ErrorMessage = "O nome deve ter até 150 caracteres.")]
    [Display(Name = "Nome da propriedade")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o proprietário.")]
    [StringLength(150, ErrorMessage = "O nome do proprietário deve ter até 150 caracteres.")]
    [Display(Name = "Proprietário")]
    public string OwnerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a cidade.")]
    [StringLength(100, ErrorMessage = "A cidade deve ter até 100 caracteres.")]
    [Display(Name = "Cidade")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o estado.")]
    [StringLength(100, ErrorMessage = "O estado deve ter até 100 caracteres.")]
    [Display(Name = "Estado")]
    public string State { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe o país.")]
    [StringLength(100, ErrorMessage = "O país deve ter até 100 caracteres.")]
    [Display(Name = "País")]
    public string Country { get; set; } = string.Empty;

    [Required(ErrorMessage = "Informe a área total.")]
    [Range(typeof(decimal), "0.01", "9999999999999999.99",
        ErrorMessage = "A área deve ser maior que zero.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Área total (hectares)")]
    public decimal TotalAreaHectares { get; set; }

    [Range(typeof(decimal), "-90", "90",
        ErrorMessage = "A latitude deve estar entre -90 e 90.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Latitude")]
    public decimal? Latitude { get; set; }

    [Range(typeof(decimal), "-180", "180",
        ErrorMessage = "A longitude deve estar entre -180 e 180.",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Longitude")]
    public decimal? Longitude { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Latitude.HasValue != Longitude.HasValue)
        {
            yield return new ValidationResult(
                "Informe latitude e longitude juntas ou deixe ambas em branco.",
                [nameof(Latitude), nameof(Longitude)]);
        }
    }
}

public sealed class PropertyCreateViewModel : PropertyFormViewModel
{
}

public sealed class PropertyEditViewModel : PropertyFormViewModel
{
    [Required]
    public int Id { get; set; }
}

public sealed class PropertyDetailsViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string OwnerName { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string State { get; init; } = string.Empty;

    public string Country { get; init; } = string.Empty;

    public decimal TotalAreaHectares { get; init; }

    public decimal? Latitude { get; init; }

    public decimal? Longitude { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class PropertyDeleteViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Location { get; init; } = string.Empty;
}

