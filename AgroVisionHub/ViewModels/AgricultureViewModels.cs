using System.ComponentModel.DataAnnotations;
using AgroVisionHub.Models.Entities;

namespace AgroVisionHub.ViewModels;

public sealed class AgriculturalProductIndexViewModel
{
    public ProductCategory? Category { get; set; }

    public IReadOnlyList<AgriculturalProductListItemViewModel> Products { get; set; } = [];
}

public sealed class AgriculturalProductListItemViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public ProductCategory Category { get; init; }

    public string UnitOfMeasure { get; init; } = string.Empty;

    public string? ActiveIngredient { get; init; }

    public int StockLotCount { get; init; }
}

public abstract class AgriculturalProductFormViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Informe o nome do produto.")]
    [StringLength(150)]
    [Display(Name = "Nome")]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Fabricante")]
    public string? Manufacturer { get; set; }

    [EnumDataType(typeof(ProductCategory), ErrorMessage = "Selecione uma categoria válida.")]
    [Display(Name = "Categoria")]
    public ProductCategory Category { get; set; }

    [Required(ErrorMessage = "Informe a unidade de medida.")]
    [StringLength(20)]
    [Display(Name = "Unidade de medida")]
    public string UnitOfMeasure { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Descrição")]
    public string? Description { get; set; }

    [StringLength(200)]
    [Display(Name = "Princípio ativo, quando aplicável")]
    public string? ActiveIngredient { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Category))
        {
            yield return new ValidationResult(
                "Selecione uma categoria válida.",
                [nameof(Category)]);
        }
    }
}

public sealed class AgriculturalProductCreateViewModel : AgriculturalProductFormViewModel
{
}

public sealed class AgriculturalProductEditViewModel : AgriculturalProductFormViewModel
{
    [Required]
    public int Id { get; set; }
}

public sealed class AgriculturalProductDetailsViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Manufacturer { get; init; }

    public ProductCategory Category { get; init; }

    public string UnitOfMeasure { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? ActiveIngredient { get; init; }

    public IReadOnlyList<StockLotListItemViewModel> StockLots { get; set; } = [];
}

public sealed class InventoryIndexViewModel
{
    public int? PropertyId { get; set; }

    public int? ProductId { get; set; }

    public bool LowStockOnly { get; set; }

    public bool NearExpiryOnly { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<AgriculturalProductOptionViewModel> Products { get; set; } = [];

    public IReadOnlyList<StockLotListItemViewModel> StockLots { get; set; } = [];
}

public sealed class AgriculturalProductOptionViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string UnitOfMeasure { get; init; } = string.Empty;
}

public class StockLotListItemViewModel
{
    public int Id { get; init; }

    public int PropertyId { get; init; }

    public int ProductId { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public string ProductName { get; init; } = string.Empty;

    public ProductCategory Category { get; init; }

    public string UnitOfMeasure { get; init; } = string.Empty;

    public string LotNumber { get; init; } = string.Empty;

    public decimal AvailableQuantity { get; init; }

    public decimal MinimumQuantity { get; init; }

    public DateOnly? ExpiresOn { get; init; }

    public string? StorageLocation { get; init; }

    public bool IsLowStock => AvailableQuantity <= MinimumQuantity;
}

public sealed class StockLotReceiveViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma propriedade sua.")]
    [Display(Name = "Propriedade")]
    public int PropertyId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um produto seu.")]
    [Display(Name = "Produto")]
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Informe o número do lote.")]
    [StringLength(100)]
    [Display(Name = "Número do lote")]
    public string LotNumber { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.001", "999999999999999.999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "A quantidade de entrada deve ser maior que zero.")]
    [Display(Name = "Quantidade recebida")]
    public decimal Quantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "O estoque mínimo não pode ser negativo.")]
    [Display(Name = "Estoque mínimo")]
    public decimal MinimumQuantity { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Validade")]
    public DateOnly? ExpiresOn { get; set; }

    [StringLength(150)]
    [Display(Name = "Local de armazenamento")]
    public string? StorageLocation { get; set; }

    [Required(ErrorMessage = "Informe a justificativa/documento da entrada.")]
    [StringLength(500)]
    [Display(Name = "Motivo da entrada")]
    public string Reason { get; set; } = string.Empty;

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<AgriculturalProductOptionViewModel> Products { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Quantity <= 0)
        {
            yield return new ValidationResult(
                "A quantidade de entrada deve ser maior que zero.",
                [nameof(Quantity)]);
        }
    }
}

public sealed class StockLotEditViewModel : IValidatableObject
{
    [Required]
    public int Id { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "O estoque mínimo não pode ser negativo.")]
    [Display(Name = "Estoque mínimo")]
    public decimal MinimumQuantity { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Validade")]
    public DateOnly? ExpiresOn { get; set; }

    [StringLength(150)]
    [Display(Name = "Local de armazenamento")]
    public string? StorageLocation { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinimumQuantity < 0)
        {
            yield return new ValidationResult(
                "O estoque mínimo não pode ser negativo.",
                [nameof(MinimumQuantity)]);
        }
    }
}

public sealed class StockMovementCreateViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione um lote válido.")]
    public int StockLotId { get; set; }

    [EnumDataType(typeof(StockMovementType), ErrorMessage = "Selecione um tipo de movimento válido.")]
    [Display(Name = "Tipo")]
    public StockMovementType Type { get; set; }

    [Range(typeof(decimal), "-999999999999999.999", "999999999999999.999",
        ParseLimitsInInvariantCulture = true)]
    [Display(Name = "Quantidade (ajuste pode ser positivo ou negativo)")]
    public decimal Quantity { get; set; }

    [Required(ErrorMessage = "Informe o motivo do movimento.")]
    [StringLength(500)]
    [Display(Name = "Motivo")]
    public string Reason { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string LotNumber { get; set; } = string.Empty;

    public string UnitOfMeasure { get; set; } = string.Empty;

    public decimal CurrentBalance { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Type))
        {
            yield return new ValidationResult("Selecione um tipo de movimento válido.", [nameof(Type)]);
        }

        if ((Type == StockMovementType.Entry || Type == StockMovementType.Exit) && Quantity <= 0)
        {
            yield return new ValidationResult(
                "Entradas e saídas devem ter quantidade maior que zero.",
                [nameof(Quantity)]);
        }
        else if (Type == StockMovementType.Adjustment && Quantity == 0)
        {
            yield return new ValidationResult(
                "O ajuste deve alterar o saldo por uma quantidade diferente de zero.",
                [nameof(Quantity)]);
        }
    }
}

public sealed class StockMovementListItemViewModel
{
    public int Id { get; init; }

    public StockMovementType Type { get; init; }

    public decimal QuantityChange { get; init; }

    public decimal BalanceAfter { get; init; }

    public string Reason { get; init; } = string.Empty;

    public DateTimeOffset OccurredAt { get; init; }

    public int? OperationId { get; init; }
}

public sealed class StockLotDetailsViewModel : StockLotListItemViewModel
{
    public IReadOnlyList<StockMovementListItemViewModel> Movements { get; set; } = [];
}

public sealed class AgriculturalOperationIndexViewModel
{
    public int? PropertyId { get; set; }

    public int? FieldId { get; set; }

    public int? ProductId { get; set; }

    public AgriculturalOperationStatus? Status { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<FieldOptionViewModel> Fields { get; set; } = [];

    public IReadOnlyList<AgriculturalProductOptionViewModel> Products { get; set; } = [];

    public IReadOnlyList<AgriculturalOperationListItemViewModel> Operations { get; set; } = [];
}

public sealed class FieldOptionViewModel
{
    public int Id { get; init; }

    public int PropertyId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;
}

public sealed class StockLotOptionViewModel
{
    public int Id { get; init; }

    public int ProductId { get; init; }

    public int PropertyId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public string UnitOfMeasure { get; init; } = string.Empty;

    public string LotNumber { get; init; } = string.Empty;

    public decimal AvailableQuantity { get; init; }

    public DateOnly? ExpiresOn { get; init; }
}

public abstract class AgriculturalOperationFormViewModel : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione uma propriedade sua.")]
    [Display(Name = "Propriedade")]
    public int PropertyId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um talhão da propriedade.")]
    [Display(Name = "Talhão")]
    public int FieldId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um produto seu.")]
    [Display(Name = "Produto")]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione um lote de estoque.")]
    [Display(Name = "Lote de estoque")]
    public int StockLotId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "A quantidade utilizada deve ser maior que zero.")]
    [Display(Name = "Quantidade utilizada")]
    public decimal QuantityUsed { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "A área tratada deve ser maior que zero.")]
    [Display(Name = "Área tratada (hectares)")]
    public decimal AreaTreatedHectares { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999",
        ParseLimitsInInvariantCulture = true,
        ErrorMessage = "A dose deve ser maior que zero.")]
    [Display(Name = "Dose por hectare (opcional)")]
    public decimal? DosePerHectare { get; set; }

    [Display(Name = "Trator (opcional)")]
    public int? TractorId { get; set; }

    [Display(Name = "Implemento (opcional)")]
    public int? ImplementId { get; set; }

    [Required(ErrorMessage = "Informe o operador.")]
    [StringLength(150)]
    [Display(Name = "Operador")]
    public string OperatorName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Data da operação")]
    public DateOnly OperationDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [StringLength(2000)]
    [Display(Name = "Observações")]
    public string? Notes { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<FieldOptionViewModel> Fields { get; set; } = [];

    public IReadOnlyList<AgriculturalProductOptionViewModel> Products { get; set; } = [];

    public IReadOnlyList<StockLotOptionViewModel> StockLots { get; set; } = [];

    public IReadOnlyList<EquipmentOptionViewModel> Tractors { get; set; } = [];

    public IReadOnlyList<EquipmentOptionViewModel> Implements { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (OperationDate == default)
        {
            yield return new ValidationResult(
                "Informe a data da operação.",
                [nameof(OperationDate)]);
        }

        if (TractorId is <= 0)
        {
            yield return new ValidationResult("Selecione um trator válido.", [nameof(TractorId)]);
        }

        if (ImplementId is <= 0)
        {
            yield return new ValidationResult("Selecione um implemento válido.", [nameof(ImplementId)]);
        }
    }
}

public sealed class AgriculturalOperationCreateViewModel : AgriculturalOperationFormViewModel
{
}

public sealed class AgriculturalOperationListItemViewModel
{
    public int Id { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public string FieldName { get; init; } = string.Empty;

    public string ProductName { get; init; } = string.Empty;

    public string UnitOfMeasure { get; init; } = string.Empty;

    public decimal QuantityUsed { get; init; }

    public decimal AreaTreatedHectares { get; init; }

    public string OperatorName { get; init; } = string.Empty;

    public DateOnly OperationDate { get; init; }

    public AgriculturalOperationStatus Status { get; init; }
}

public sealed class AgriculturalOperationDetailsViewModel
{
    public int Id { get; init; }

    public int PropertyId { get; init; }

    public int FieldId { get; init; }

    public int ProductId { get; init; }

    public int StockLotId { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public string FieldName { get; init; } = string.Empty;

    public decimal FieldAreaHectares { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string UnitOfMeasure { get; init; } = string.Empty;

    public string LotNumber { get; init; } = string.Empty;

    public decimal AvailableQuantity { get; init; }

    public decimal QuantityUsed { get; init; }

    public decimal AreaTreatedHectares { get; init; }

    public decimal? DosePerHectare { get; init; }

    public string? TractorName { get; init; }

    public string? ImplementName { get; init; }

    public string OperatorName { get; init; } = string.Empty;

    public DateOnly OperationDate { get; init; }

    public string? Notes { get; init; }

    public AgriculturalOperationStatus Status { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? ConfirmedAt { get; init; }
}

public sealed class AgriculturalOperationDashboardItemViewModel
{
    public int Id { get; init; }

    public string PropertyName { get; init; } = string.Empty;

    public string FieldName { get; init; } = string.Empty;

    public string ProductName { get; init; } = string.Empty;

    public decimal AreaTreatedHectares { get; init; }

    public DateOnly OperationDate { get; init; }

    public AgriculturalOperationStatus Status { get; init; }
}

public sealed class PropertyOperationSummaryViewModel
{
    public string PropertyName { get; init; } = string.Empty;

    public int ConfirmedOperationCount { get; init; }

    public decimal TreatedAreaHectares { get; init; }
}

public sealed class MapFieldFeatureViewModel
{
    public int Id { get; init; }

    public int PropertyId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string PropertyName { get; init; } = string.Empty;

    public decimal AreaHectares { get; init; }

    public decimal? CalculatedAreaHectares { get; init; }

    public decimal? Latitude { get; init; }

    public decimal? Longitude { get; init; }

    public string? BoundaryCoordinates { get; init; }

    public int OperationCount { get; init; }

    public string? SoilType { get; init; }

    public string CropType { get; init; } = string.Empty;

    public DateOnly? PlantingDate { get; init; }

    public DateOnly? ExpectedHarvestDate { get; init; }

    public int OpenAlertCount { get; init; }

    public int AssignedAlertCount { get; init; }
}

public sealed class MapPropertyFeatureViewModel
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string City { get; init; } = string.Empty;

    public string State { get; init; } = string.Empty;

    public decimal? Latitude { get; init; }

    public decimal? Longitude { get; init; }
}

public sealed class FarmMapViewModel
{
    public int? PropertyId { get; set; }

    public int? FieldId { get; set; }

    public string? PropertyName { get; set; }

    public IReadOnlyList<PropertyOptionViewModel> Properties { get; set; } = [];

    public IReadOnlyList<FieldOptionViewModel> Fields { get; set; } = [];

    public IReadOnlyList<MapPropertyFeatureViewModel> PropertyFeatures { get; set; } = [];

    public IReadOnlyList<MapFieldFeatureViewModel> FieldFeatures { get; set; } = [];

    public IReadOnlyList<AgriculturalOperationDashboardItemViewModel> RelatedOperations { get; set; } = [];
}
