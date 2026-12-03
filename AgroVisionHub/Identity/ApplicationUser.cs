using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using AgroVisionHub.Models.Entities;

namespace AgroVisionHub.Identity;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    public ICollection<Property> Properties { get; set; } = new List<Property>();

    public ICollection<AgriculturalProduct> AgriculturalProducts { get; set; } =
        new List<AgriculturalProduct>();
}
