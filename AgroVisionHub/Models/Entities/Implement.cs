using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public class Implement
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Manufacturer { get; set; }

    [MaxLength(100)]
    public string? Model { get; set; }

    [MaxLength(100)]
    public string? SerialNumber { get; set; }

    public int PropertyId { get; set; }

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
