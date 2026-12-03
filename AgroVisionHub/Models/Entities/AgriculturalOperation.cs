using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgroVisionHub.Models.Entities;

public class AgriculturalOperation
{
    public int Id { get; set; }

    public AgriculturalOperationStatus Status { get; set; } = AgriculturalOperationStatus.Draft;

    public DateOnly OperationDate { get; set; }

    [Required]
    [MaxLength(150)]
    public string OperatorName { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,3)")]
    public decimal QuantityUsed { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal AreaTreatedHectares { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal? DosePerHectare { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ConfirmedAt { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public int PropertyId { get; set; }

    public int FieldId { get; set; }

    public int ProductId { get; set; }

    public int StockLotId { get; set; }

    public int? TractorId { get; set; }

    public int? ImplementId { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];

    public Property Property { get; set; } = null!;

    public Field Field { get; set; } = null!;

    public AgriculturalProduct Product { get; set; } = null!;

    public StockLot StockLot { get; set; } = null!;

    public Tractor? Tractor { get; set; }

    public Implement? Implement { get; set; }

    public StockMovement? StockMovement { get; set; }
}
