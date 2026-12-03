using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public class FieldAlert
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public FieldAlertCategory Category { get; set; }

    public FieldAlertSeverity Severity { get; set; }

    public FieldAlertStatus Status { get; set; } = FieldAlertStatus.Open;

    public DateTimeOffset ReportedAt { get; set; }

    public DateTimeOffset? ResolvedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public int PropertyId { get; set; }

    public int FieldId { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public Property Property { get; set; } = null!;

    public Field Field { get; set; } = null!;

    public ICollection<DroneAlertAssignment> DroneAssignments { get; set; } =
        new List<DroneAlertAssignment>();
}
