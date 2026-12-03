using System.ComponentModel.DataAnnotations;

namespace AgroVisionHub.Models.Entities;

public enum ProductCategory
{
    [Display(Name = "Sementes")]
    Seeds = 1,

    [Display(Name = "Fertilizantes")]
    Fertilizer = 2,

    [Display(Name = "Defensivos agrícolas")]
    CropProtection = 3,

    [Display(Name = "Corretivos de solo")]
    SoilAmendment = 4,

    [Display(Name = "Outros insumos")]
    Other = 5
}

public enum StockMovementType
{
    [Display(Name = "Entrada")]
    Entry = 1,

    [Display(Name = "Saída")]
    Exit = 2,

    [Display(Name = "Ajuste")]
    Adjustment = 3
}

public enum AgriculturalOperationStatus
{
    [Display(Name = "Pendente")]
    Draft = 1,

    [Display(Name = "Confirmada")]
    Confirmed = 2
}
