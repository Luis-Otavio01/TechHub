using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.Services;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class FieldsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IRelationshipDependencyChecker dependencyChecker,
    ILogger<FieldsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(FieldIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var ownedFields = dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Property.OwnerUserId == ownerUserId);

        if (ModelState.IsValid && model.PropertyId.HasValue)
        {
            ownedFields = ownedFields.Where(field => field.PropertyId == model.PropertyId.Value);
        }

        if (ModelState.IsValid && !string.IsNullOrWhiteSpace(model.CropType))
        {
            var cropType = model.CropType.Trim();
            ownedFields = ownedFields.Where(field => field.CropType == cropType);
        }

        model.Properties = await GetOwnedPropertiesAsync(ownerUserId);
        model.CropTypes = await dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Property.OwnerUserId == ownerUserId)
            .Select(field => field.CropType)
            .Distinct()
            .OrderBy(cropType => cropType)
            .ToListAsync();
        model.Fields = await ownedFields
            .OrderBy(field => field.Property.Name)
            .ThenBy(field => field.Name)
            .Select(field => new FieldListItemViewModel
            {
                Id = field.Id,
                Name = field.Name,
                Code = field.Code,
                PropertyName = field.Property.Name,
                CropType = field.CropType,
                AreaHectares = field.AreaHectares,
                SoilType = field.SoilType,
                PlantingDate = field.PlantingDate,
                ExpectedHarvestDate = field.ExpectedHarvestDate
            })
            .ToListAsync();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        await PopulatePropertiesAsync(ownerUserId);
        return View(new FieldCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FieldCreateViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        var property = await GetOwnedPropertyAsync(model.PropertyId, ownerUserId);
        if (property is null)
        {
            ModelState.AddModelError(nameof(model.PropertyId),
                "Selecione uma propriedade sua.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        var code = model.Code.Trim();
        if (await CodeAlreadyExistsAsync(property.Id, code))
        {
            ModelState.AddModelError(nameof(model.Code),
                "Já existe um talhão com este código nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        var field = new Field
        {
            Name = model.Name.Trim(),
            Code = code,
            Description = NormalizeOptional(model.Description),
            AreaHectares = model.AreaHectares,
            CropType = model.CropType.Trim(),
            SoilType = NormalizeOptional(model.SoilType),
            PlantingDate = model.PlantingDate,
            ExpectedHarvestDate = model.ExpectedHarvestDate,
            Latitude = model.Latitude,
            Longitude = model.Longitude,
            BoundaryCoordinates = NormalizeOptional(model.BoundaryCoordinates),
            CreatedAt = DateTimeOffset.UtcNow,
            PropertyId = property.Id
        };

        dbContext.Fields.Add(field);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            ModelState.AddModelError(nameof(model.Code),
                "Já existe um talhão com este código nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = field.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Id == id && field.Property.OwnerUserId == ownerUserId)
            .Select(field => new FieldDetailsViewModel
            {
                Id = field.Id,
                Name = field.Name,
                Code = field.Code,
                Description = field.Description,
                PropertyName = field.Property.Name,
                PropertyId = field.PropertyId,
                AreaHectares = field.AreaHectares,
                CropType = field.CropType,
                SoilType = field.SoilType,
                PlantingDate = field.PlantingDate,
                ExpectedHarvestDate = field.ExpectedHarvestDate,
                Latitude = field.Latitude,
                Longitude = field.Longitude,
                BoundaryCoordinates = field.BoundaryCoordinates,
                CreatedAt = field.CreatedAt
            })
            .SingleOrDefaultAsync();

        if (model is null)
        {
            return NotFound();
        }

        model.RecentOperations = await dbContext.AgriculturalOperations
            .AsNoTracking()
            .Where(operation => operation.FieldId == id
                && operation.OwnerUserId == ownerUserId
                && operation.Property.OwnerUserId == ownerUserId)
            .OrderByDescending(operation => operation.OperationDate)
            .Take(10)
            .Select(operation => new AgriculturalOperationDashboardItemViewModel
            {
                Id = operation.Id,
                PropertyName = operation.Property.Name,
                FieldName = operation.Field.Name,
                ProductName = operation.Product.Name,
                AreaTreatedHectares = operation.AreaTreatedHectares,
                OperationDate = operation.OperationDate,
                Status = operation.Status
            })
            .ToListAsync();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var field = await GetOwnedFieldAsync(id, ownerUserId);
        if (field is null)
        {
            return NotFound();
        }

        var model = ToEditViewModel(field);
        await PopulatePropertiesAsync(ownerUserId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FieldEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var field = await GetOwnedFieldAsync(id, ownerUserId);
        if (field is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        var property = await GetOwnedPropertyAsync(model.PropertyId, ownerUserId);
        if (property is null)
        {
            ModelState.AddModelError(nameof(model.PropertyId),
                "Selecione uma propriedade sua.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        if (property.Id != field.PropertyId
            && await dbContext.AgriculturalOperations.AnyAsync(operation =>
                operation.FieldId == field.Id && operation.OwnerUserId == ownerUserId))
        {
            ModelState.AddModelError(nameof(model.PropertyId),
                "A propriedade do talhão não pode ser alterada após o registro de operações.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        var code = model.Code.Trim();
        if (await CodeAlreadyExistsAsync(property.Id, code, field.Id))
        {
            ModelState.AddModelError(nameof(model.Code),
                "Já existe um talhão com este código nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        field.Name = model.Name.Trim();
        field.Code = code;
        field.Description = NormalizeOptional(model.Description);
        field.AreaHectares = model.AreaHectares;
        field.CropType = model.CropType.Trim();
        field.SoilType = NormalizeOptional(model.SoilType);
        field.PlantingDate = model.PlantingDate;
        field.ExpectedHarvestDate = model.ExpectedHarvestDate;
        field.Latitude = model.Latitude;
        field.Longitude = model.Longitude;
        field.BoundaryCoordinates = NormalizeOptional(model.BoundaryCoordinates);
        field.PropertyId = property.Id;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            ModelState.AddModelError(nameof(model.Code),
                "Já existe um talhão com este código nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is SqlException { Number: 547 })
        {
            logger.LogWarning(exception,
                "Mudança de propriedade do talhão {FieldId} bloqueada por registros relacionados.",
                field.Id);
            ModelState.AddModelError(nameof(model.PropertyId),
                "A propriedade do talhão não pode ser alterada enquanto houver registros relacionados.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = field.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Id == id && field.Property.OwnerUserId == ownerUserId)
            .Select(field => new FieldDeleteViewModel
            {
                Id = field.Id,
                Name = field.Name,
                Code = field.Code,
                PropertyName = field.Property.Name
            })
            .SingleOrDefaultAsync();

        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var field = await GetOwnedFieldAsync(id, ownerUserId);
        if (field is null)
        {
            return NotFound();
        }

        if (await dependencyChecker.HasDependentsAsync<Field>(field.Id))
        {
            ModelState.AddModelError(string.Empty,
                "Este talhão possui registros relacionados e não pode ser excluído.");
            return View("Delete", ToDeleteViewModel(field));
        }

        dbContext.Fields.Remove(field);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is SqlException { Number: 547 })
        {
            logger.LogWarning(exception,
                "Exclusão do talhão {FieldId} bloqueada por registros relacionados.",
                field.Id);
            ModelState.AddModelError(string.Empty,
                "Este talhão possui registros relacionados e não pode ser excluído.");
            return View("Delete", ToDeleteViewModel(field));
        }

        TempData["FieldStatusMessage"] = "O talhão foi excluído.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<PropertyOptionViewModel>> GetOwnedPropertiesAsync(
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

    private async Task PopulatePropertiesAsync(string ownerUserId)
    {
        ViewBag.Properties = await GetOwnedPropertiesAsync(ownerUserId);
    }

    private Task<Property?> GetOwnedPropertyAsync(int propertyId, string ownerUserId) =>
        dbContext.Properties
            .AsNoTracking()
            .SingleOrDefaultAsync(property =>
                property.Id == propertyId && property.OwnerUserId == ownerUserId);

    private Task<Field?> GetOwnedFieldAsync(int fieldId, string ownerUserId) =>
        dbContext.Fields
            .Include(field => field.Property)
            .SingleOrDefaultAsync(field =>
                field.Id == fieldId && field.Property.OwnerUserId == ownerUserId);

    private Task<bool> CodeAlreadyExistsAsync(int propertyId, string code, int? exceptFieldId = null) =>
        dbContext.Fields.AnyAsync(field =>
            field.PropertyId == propertyId
            && field.Code == code
            && (!exceptFieldId.HasValue || field.Id != exceptFieldId.Value));

    private static FieldEditViewModel ToEditViewModel(Field field) => new()
    {
        Id = field.Id,
        PropertyId = field.PropertyId,
        Name = field.Name,
        Code = field.Code,
        Description = field.Description,
        AreaHectares = field.AreaHectares,
        CropType = field.CropType,
        SoilType = field.SoilType,
        PlantingDate = field.PlantingDate,
        ExpectedHarvestDate = field.ExpectedHarvestDate,
        Latitude = field.Latitude,
        Longitude = field.Longitude,
        BoundaryCoordinates = field.BoundaryCoordinates
    };

    private static FieldDeleteViewModel ToDeleteViewModel(Field field) => new()
    {
        Id = field.Id,
        Name = field.Name,
        Code = field.Code,
        PropertyName = field.Property.Name
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
