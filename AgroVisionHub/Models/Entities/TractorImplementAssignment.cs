using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public class TractorImplementAssignment
{
    public int Id { get; set; }

    public int PropertyId { get; set; }

    public int TractorId { get; set; }

    public int ImplementId { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? EndedAt { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public Property Property { get; set; } = null!;

    public Tractor Tractor { get; set; } = null!;

    public Implement Implement { get; set; } = null!;
}
