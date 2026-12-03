using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgroVisionHub.Models.Entities;

public class Field
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal AreaHectares { get; set; }

    [Required]
    [MaxLength(100)]
    public string CropType { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? SoilType { get; set; }

    public DateOnly? PlantingDate { get; set; }

    public DateOnly? ExpectedHarvestDate { get; set; }

    [Range(typeof(decimal), "-90", "90", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(9,6)")]
    public decimal? Latitude { get; set; }

    [Range(typeof(decimal), "-180", "180", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(9,6)")]
    public decimal? Longitude { get; set; }

    // O GeoJSON em texto facilita a futura migração para tipos espaciais do SQL Server.
    [MaxLength(262144)]
    [Column(TypeName = "nvarchar(max)")]
    public string? BoundaryCoordinates { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int PropertyId { get; set; }

    public Property Property { get; set; } = null!;

    public ICollection<AgriculturalOperation> AgriculturalOperations { get; set; } =
        new List<AgriculturalOperation>();

    public ICollection<FieldAlert> Alerts { get; set; } = new List<FieldAlert>();
}
