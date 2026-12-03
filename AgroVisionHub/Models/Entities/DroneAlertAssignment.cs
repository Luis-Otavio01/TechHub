using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public class DroneAlertAssignment
{
    public int Id { get; set; }

    public int FieldAlertId { get; set; }

    public int DroneId { get; set; }

    public int PropertyId { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public DateTimeOffset AssignedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    [MaxLength(1000)]
    public string? OperatorNotes { get; set; }

    public FieldAlert FieldAlert { get; set; } = null!;

    public Drone Drone { get; set; } = null!;

    public Property Property { get; set; } = null!;
}
