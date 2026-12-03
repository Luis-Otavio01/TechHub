using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgroVisionHub.Models.Entities;

public class StockLot
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string LotNumber { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "999999999999999.999",
        ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(18,3)")]
    public decimal AvailableQuantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999",
        ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(18,3)")]
    public decimal MinimumQuantity { get; set; }

    public DateOnly? ExpiresOn { get; set; }

    [MaxLength(150)]
    public string? StorageLocation { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public int PropertyId { get; set; }

    public int ProductId { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public Property Property { get; set; } = null!;

    public AgriculturalProduct Product { get; set; } = null!;

    public ICollection<StockMovement> Movements { get; set; } = new List<StockMovement>();

    public ICollection<AgriculturalOperation> Operations { get; set; } =
        new List<AgriculturalOperation>();
}
