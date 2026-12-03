using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgroVisionHub.Models.Entities;

public class Tractor
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Manufacturer { get; set; }

    [MaxLength(100)]
    public string? Model { get; set; }

    [Range(1900, 2100)]
    public int ManufacturingYear { get; set; }

    [MaxLength(100)]
    public string? SerialNumber { get; set; }

    public int PropertyId { get; set; }

    [Range(typeof(decimal), "0", "99999999999.9", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(12,1)")]
    public decimal CurrentHourMeter { get; set; }

    public EquipmentStatus Status { get; set; } = EquipmentStatus.Active;

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public Property Property { get; set; } = null!;

    public ICollection<TractorImplementAssignment> Assignments { get; set; } =
        new List<TractorImplementAssignment>();

    public ICollection<EquipmentMaintenance> Maintenances { get; set; } =
        new List<EquipmentMaintenance>();

    public ICollection<AgriculturalOperation> AgriculturalOperations { get; set; } =
        new List<AgriculturalOperation>();
}
