using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public enum FieldAlertCategory
{
    [Display(Name = "Pragas ou insetos observados")]
    PestObservation = 1,

    [Display(Name = "Sinais de doença observados")]
    DiseaseObservation = 2,

    [Display(Name = "Estresse hídrico observado")]
    WaterStressObservation = 3,

    [Display(Name = "Danos observados")]
    CropDamage = 4,

    [Display(Name = "Outra observação")]
    Other = 5
}

public enum FieldAlertSeverity
{
    [Display(Name = "Baixa")]
    Low = 1,

    [Display(Name = "Média")]
    Medium = 2,

    [Display(Name = "Alta")]
    High = 3
}

public enum FieldAlertStatus
{
    [Display(Name = "Aberto")]
    Open = 1,

    [Display(Name = "Vistoria atribuída")]
    Assigned = 2,

    [Display(Name = "Resolvido")]
    Resolved = 3
}
