using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public enum EquipmentStatus
{
    [Display(Name = "Ativo")]
    Active = 1,

    [Display(Name = "Em manutenção")]
    UnderMaintenance = 2,

    [Display(Name = "Inativo")]
    Inactive = 3,

    [Display(Name = "Baixado")]
    Retired = 4
}

public enum EquipmentMaintenanceType
{
    [Display(Name = "Preventiva")]
    Preventive = 1,

    [Display(Name = "Corretiva")]
    Corrective = 2
}

public enum EquipmentKind
{
    [Display(Name = "Trator")]
    Tractor = 1,

    [Display(Name = "Implemento")]
    Implement = 2
}
