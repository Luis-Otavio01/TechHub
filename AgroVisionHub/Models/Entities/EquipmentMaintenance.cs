using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgroVisionHub.Models.Entities;

public class EquipmentMaintenance
{
    public int Id { get; set; }

    public EquipmentMaintenanceType MaintenanceType { get; set; }

    public DateOnly MaintainedOn { get; set; }

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal? Cost { get; set; }

    [Range(typeof(decimal), "0", "99999999999.9", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(12,1)")]
    public decimal? HourMeter { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public int PropertyId { get; set; }

    public int? TractorId { get; set; }

    public int? ImplementId { get; set; }

    public Property Property { get; set; } = null!;

    public Tractor? Tractor { get; set; }

    public Implement? Implement { get; set; }
}
