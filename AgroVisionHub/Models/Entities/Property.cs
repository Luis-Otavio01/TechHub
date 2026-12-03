using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using AgroVisionHub.Identity;

namespace AgroVisionHub.Models.Entities;

public class Property
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string OwnerName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string State { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Country { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999999999.99", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAreaHectares { get; set; }

    [Range(typeof(decimal), "-90", "90", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(9,6)")]
    public decimal? Latitude { get; set; }

    [Range(typeof(decimal), "-180", "180", ParseLimitsInInvariantCulture = true)]
    [Column(TypeName = "decimal(9,6)")]
    public decimal? Longitude { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    [Required]
    [MaxLength(450)]
    public string OwnerUserId { get; set; } = string.Empty;

    public ApplicationUser OwnerUser { get; set; } = null!;

    public ICollection<Field> Fields { get; set; } = new List<Field>();

    public ICollection<Drone> Drones { get; set; } = new List<Drone>();

    public ICollection<FieldAlert> FieldAlerts { get; set; } = new List<FieldAlert>();

    public ICollection<Tractor> Tractors { get; set; } = new List<Tractor>();

    public ICollection<Implement> Implements { get; set; } = new List<Implement>();

    public ICollection<StockLot> StockLots { get; set; } = new List<StockLot>();

    public ICollection<AgriculturalOperation> AgriculturalOperations { get; set; } =
        new List<AgriculturalOperation>();
}
