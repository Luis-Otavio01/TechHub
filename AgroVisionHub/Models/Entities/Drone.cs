using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public class Drone
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Manufacturer { get; set; }

    [MaxLength(100)]
    public string? Model { get; set; }

    [MaxLength(100)]
    public string? SerialNumber { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public EquipmentStatus Status { get; set; } = EquipmentStatus.Active;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }

    public int PropertyId { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public Property Property { get; set; } = null!;

    public ICollection<DroneAlertAssignment> AlertAssignments { get; set; } =
        new List<DroneAlertAssignment>();
}
