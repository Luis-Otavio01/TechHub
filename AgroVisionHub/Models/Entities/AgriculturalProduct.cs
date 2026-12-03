using System.ComponentModel.DataAnnotations;
using AgroVisionHub.Identity;

namespace AgroVisionHub.Models.Entities;

public class AgriculturalProduct
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Manufacturer { get; set; }

    public ProductCategory Category { get; set; }

    [Required]
    [MaxLength(20)]
    public string UnitOfMeasure { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(200)]
    public string? ActiveIngredient { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public ApplicationUser OwnerUser { get; set; } = null!;

    public ICollection<StockLot> StockLots { get; set; } = new List<StockLot>();

    public ICollection<AgriculturalOperation> Operations { get; set; } =
        new List<AgriculturalOperation>();
}
