using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.Services.Agriculture;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class AgriculturalOperationsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    AgriculturalOperationService operationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(AgriculturalOperationIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = dbContext.AgriculturalOperations
            .AsNoTracking()
            .Where(operation => operation.OwnerUserId == ownerUserId
                && operation.Property.OwnerUserId == ownerUserId);
        if (ModelState.IsValid)
        {
            if (model.PropertyId.HasValue)
            {
                query = query.Where(operation => operation.PropertyId == model.PropertyId.Value);
            }

            if (model.FieldId.HasValue)
            {
                query = query.Where(operation => operation.FieldId == model.FieldId.Value);
            }

            if (model.ProductId.HasValue)
            {
                query = query.Where(operation => operation.ProductId == model.ProductId.Value);
            }

            if (model.Status.HasValue && Enum.IsDefined(model.Status.Value))
            {
                query = query.Where(operation => operation.Status == model.Status.Value);
            }
        }

        model.Properties = await GetOwnedProperties(ownerUserId);
        model.Fields = await GetOwnedFields(ownerUserId, model.PropertyId);
        model.Products = await GetOwnedProducts(ownerUserId);
        model.Operations = await query
            .OrderByDescending(operation => operation.OperationDate)
            .ThenByDescending(operation => operation.Id)
            .Select(operation => new AgriculturalOperationListItemViewModel
            {
                Id = operation.Id,
                PropertyName = operation.Property.Name,
                FieldName = operation.Field.Name,
                ProductName = operation.Product.Name,
                UnitOfMeasure = operation.Product.UnitOfMeasure,
                QuantityUsed = operation.QuantityUsed,
                AreaTreatedHectares = operation.AreaTreatedHectares,
                OperatorName = operation.OperatorName,
                OperationDate = operation.OperationDate,
                Status = operation.Status
            })
            .ToListAsync();

        ViewData["StatusMessage"] = TempData["OperationStatus"];
        ViewData["ErrorMessage"] = TempData["OperationError"];
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? propertyId, int? fieldId)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = new AgriculturalOperationCreateViewModel
        {
            PropertyId = propertyId ?? 0,
            FieldId = fieldId ?? 0
        };
        await PopulateOptionsAsync(model, ownerUserId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AgriculturalOperationCreateViewModel input)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(input, ownerUserId);
            return View(input);
        }

        var propertyExists = await dbContext.Properties.AnyAsync(property =>
            property.Id == input.PropertyId && property.OwnerUserId == ownerUserId);
        if (!propertyExists)
        {
            ModelState.AddModelError(nameof(input.PropertyId), "Selecione uma propriedade sua.");
            await PopulateOptionsAsync(input, ownerUserId);
            return View(input);
        }

        var fieldExists = await dbContext.Fields.AnyAsync(field =>
            field.Id == input.FieldId
            && field.PropertyId == input.PropertyId
            && field.Property.OwnerUserId == ownerUserId);
        if (!fieldExists)
        {
            ModelState.AddModelError(nameof(input.FieldId),
                "Selecione um talhão pertencente à propriedade escolhida.");
            await PopulateOptionsAsync(input, ownerUserId);
            return View(input);
        }

        var productExists = await dbContext.AgriculturalProducts.AnyAsync(product =>
            product.Id == input.ProductId && product.OwnerUserId == ownerUserId);
        if (!productExists)
        {
            ModelState.AddModelError(nameof(input.ProductId), "Selecione um produto do seu catálogo.");
            await PopulateOptionsAsync(input, ownerUserId);
            return View(input);
        }

        var lotExists = await dbContext.StockLots.AnyAsync(lot =>
            lot.Id == input.StockLotId
            && lot.PropertyId == input.PropertyId
            && lot.ProductId == input.ProductId
            && lot.OwnerUserId == ownerUserId
            && lot.Property.OwnerUserId == ownerUserId);
        if (!lotExists)
        {
            ModelState.AddModelError(nameof(input.StockLotId),
                "Selecione um lote do produto e da propriedade escolhidos.");
            await PopulateOptionsAsync(input, ownerUserId);
            return View(input);
        }

        if (input.TractorId.HasValue
            && !await dbContext.Tractors.AnyAsync(tractor =>
                tractor.Id == input.TractorId.Value
                && tractor.PropertyId == input.PropertyId
                && tractor.Property.OwnerUserId == ownerUserId
                && tractor.Status == EquipmentStatus.Active))
        {
            ModelState.AddModelError(nameof(input.TractorId),
                "Selecione um trator ativo da propriedade escolhida.");
            await PopulateOptionsAsync(input, ownerUserId);
            return View(input);
        }

        if (input.ImplementId.HasValue
            && !await dbContext.Implements.AnyAsync(implement =>
                implement.Id == input.ImplementId.Value
                && implement.PropertyId == input.PropertyId
                && implement.Property.OwnerUserId == ownerUserId
                && implement.Status == EquipmentStatus.Active))
        {
            ModelState.AddModelError(nameof(input.ImplementId),
                "Selecione um implemento ativo da propriedade escolhida.");
            await PopulateOptionsAsync(input, ownerUserId);
            return View(input);
        }

        var operation = new AgriculturalOperation
        {
            OwnerUserId = ownerUserId,
            PropertyId = input.PropertyId,
            FieldId = input.FieldId,
            ProductId = input.ProductId,
            StockLotId = input.StockLotId,
            TractorId = input.TractorId,
            ImplementId = input.ImplementId,
            QuantityUsed = input.QuantityUsed,
            AreaTreatedHectares = input.AreaTreatedHectares,
            DosePerHectare = input.DosePerHectare,
            OperatorName = input.OperatorName.Trim(),
            OperationDate = input.OperationDate,
            Notes = NormalizeOptional(input.Notes),
            Status = AgriculturalOperationStatus.Draft,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.AgriculturalOperations.Add(operation);
        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = operation.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.AgriculturalOperations
            .AsNoTracking()
            .Where(operation => operation.Id == id
                && operation.OwnerUserId == ownerUserId
                && operation.Property.OwnerUserId == ownerUserId)
            .Select(operation => new AgriculturalOperationDetailsViewModel
            {
                Id = operation.Id,
                PropertyId = operation.PropertyId,
                FieldId = operation.FieldId,
                ProductId = operation.ProductId,
                StockLotId = operation.StockLotId,
                PropertyName = operation.Property.Name,
                FieldName = operation.Field.Name,
                FieldAreaHectares = operation.Field.AreaHectares,
                ProductName = operation.Product.Name,
                UnitOfMeasure = operation.Product.UnitOfMeasure,
                LotNumber = operation.StockLot.LotNumber,
                AvailableQuantity = operation.StockLot.AvailableQuantity,
                QuantityUsed = operation.QuantityUsed,
                AreaTreatedHectares = operation.AreaTreatedHectares,
                DosePerHectare = operation.DosePerHectare,
                TractorName = operation.Tractor == null ? null : operation.Tractor.Name,
                ImplementName = operation.Implement == null ? null : operation.Implement.Name,
                OperatorName = operation.OperatorName,
                OperationDate = operation.OperationDate,
                Notes = operation.Notes,
                Status = operation.Status,
                CreatedAt = operation.CreatedAt,
                ConfirmedAt = operation.ConfirmedAt
            })
            .SingleOrDefaultAsync();

        if (model is null)
        {
            return NotFound();
        }

        ViewData["StatusMessage"] = TempData["OperationStatus"];
        ViewData["ErrorMessage"] = TempData["OperationError"];
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var result = await operationService.ConfirmAsync(
            ownerUserId,
            id,
            HttpContext.RequestAborted);

        switch (result)
        {
            case OperationConfirmationStatus.Confirmed:
                TempData["OperationStatus"] =
                    "A operação foi confirmada e a saída de estoque registrada atomicamente.";
                break;
            case OperationConfirmationStatus.NotFound:
                return NotFound();
            case OperationConfirmationStatus.AlreadyConfirmed:
                TempData["OperationError"] = "Esta operação já foi confirmada e não pode ser descontada novamente.";
                break;
            case OperationConfirmationStatus.InsufficientStock:
                TempData["OperationError"] = "O lote não possui saldo suficiente para confirmar a operação.";
                break;
            case OperationConfirmationStatus.ExpiredStock:
                TempData["OperationError"] = "O lote está vencido e não pode ser usado em uma nova aplicação.";
                break;
            default:
                TempData["OperationError"] =
                    "O estoque mudou simultaneamente. Atualize os dados e tente novamente.";
                break;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateOptionsAsync(
        AgriculturalOperationFormViewModel model,
        string ownerUserId)
    {
        model.Properties = await GetOwnedProperties(ownerUserId);
        model.Fields = await GetOwnedFields(ownerUserId, model.PropertyId > 0
            ? model.PropertyId
            : null);
        model.Products = await GetOwnedProducts(ownerUserId);
        var lots = dbContext.StockLots
            .AsNoTracking()
            .Where(lot => lot.OwnerUserId == ownerUserId
                && lot.Property.OwnerUserId == ownerUserId
                && lot.AvailableQuantity > 0);
        if (model.PropertyId > 0)
        {
            lots = lots.Where(lot => lot.PropertyId == model.PropertyId);
        }

        if (model.ProductId > 0)
        {
            lots = lots.Where(lot => lot.ProductId == model.ProductId);
        }

        model.StockLots = await lots
            .OrderBy(lot => lot.Property.Name)
            .ThenBy(lot => lot.Product.Name)
            .ThenBy(lot => lot.ExpiresOn)
            .Select(lot => new StockLotOptionViewModel
            {
                Id = lot.Id,
                ProductId = lot.ProductId,
                PropertyId = lot.PropertyId,
                ProductName = lot.Product.Name,
                PropertyName = lot.Property.Name,
                UnitOfMeasure = lot.Product.UnitOfMeasure,
                LotNumber = lot.LotNumber,
                AvailableQuantity = lot.AvailableQuantity,
                ExpiresOn = lot.ExpiresOn
            })
            .ToListAsync();
        model.Tractors = await dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Property.OwnerUserId == ownerUserId
                && tractor.Status == EquipmentStatus.Active
                && (model.PropertyId <= 0 || tractor.PropertyId == model.PropertyId))
            .OrderBy(tractor => tractor.Property.Name)
            .ThenBy(tractor => tractor.Name)
            .Select(tractor => new EquipmentOptionViewModel
            {
                Id = tractor.Id,
                Kind = EquipmentKind.Tractor,
                PropertyId = tractor.PropertyId,
                PropertyName = tractor.Property.Name,
                Name = tractor.Name
            })
            .ToListAsync();
        model.Implements = await dbContext.Implements
            .AsNoTracking()
            .Where(implement => implement.Property.OwnerUserId == ownerUserId
                && implement.Status == EquipmentStatus.Active
                && (model.PropertyId <= 0 || implement.PropertyId == model.PropertyId))
            .OrderBy(implement => implement.Property.Name)
            .ThenBy(implement => implement.Name)
            .Select(implement => new EquipmentOptionViewModel
            {
                Id = implement.Id,
                Kind = EquipmentKind.Implement,
                PropertyId = implement.PropertyId,
                PropertyName = implement.Property.Name,
                Name = implement.Name
            })
            .ToListAsync();
    }

    private async Task<IReadOnlyList<PropertyOptionViewModel>> GetOwnedProperties(
        string ownerUserId) =>
        await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOptionViewModel
            {
                Id = property.Id,
                Name = property.Name
            })
            .ToListAsync();

    private async Task<IReadOnlyList<FieldOptionViewModel>> GetOwnedFields(
        string ownerUserId,
        int? propertyId) =>
        await dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Property.OwnerUserId == ownerUserId
                && (!propertyId.HasValue || field.PropertyId == propertyId.Value))
            .OrderBy(field => field.Property.Name)
            .ThenBy(field => field.Name)
            .Select(field => new FieldOptionViewModel
            {
                Id = field.Id,
                PropertyId = field.PropertyId,
                Name = field.Name,
                PropertyName = field.Property.Name
            })
            .ToListAsync();

    private async Task<IReadOnlyList<AgriculturalProductOptionViewModel>> GetOwnedProducts(
        string ownerUserId) =>
        await dbContext.AgriculturalProducts
            .AsNoTracking()
            .Where(product => product.OwnerUserId == ownerUserId)
            .OrderBy(product => product.Name)
            .Select(product => new AgriculturalProductOptionViewModel
            {
                Id = product.Id,
                Name = product.Name,
                UnitOfMeasure = product.UnitOfMeasure
            })
            .ToListAsync();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
