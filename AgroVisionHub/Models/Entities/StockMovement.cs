using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgroVisionHub.Models.Entities;

public class StockMovement
{
    public int Id { get; set; }

    public StockMovementType Type { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal QuantityChange { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal BalanceAfter { get; set; }

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public int PropertyId { get; set; }

    public int ProductId { get; set; }

    public int StockLotId { get; set; }

    public int? OperationId { get; set; }

    public StockLot StockLot { get; set; } = null!;

    public AgriculturalOperation? Operation { get; set; }
}
