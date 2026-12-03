using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class ImplementsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ILogger<ImplementsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ImplementIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = dbContext.Implements
            .AsNoTracking()
            .Where(implement => implement.Property.OwnerUserId == ownerUserId);

        if (ModelState.IsValid)
        {
            if (model.PropertyId.HasValue)
            {
                query = query.Where(implement => implement.PropertyId == model.PropertyId.Value);
            }

            if (!string.IsNullOrWhiteSpace(model.Manufacturer))
            {
                var manufacturer = model.Manufacturer.Trim();
                query = query.Where(implement => implement.Manufacturer == manufacturer);
            }

            if (model.Status.HasValue)
            {
                query = query.Where(implement => implement.Status == model.Status.Value);
            }
        }

        model.Properties = await GetOwnedPropertiesAsync(ownerUserId);
        model.Manufacturers = await dbContext.Implements
            .AsNoTracking()
            .Where(implement => implement.Property.OwnerUserId == ownerUserId
                && implement.Manufacturer != null)
            .Select(implement => implement.Manufacturer!)
            .Distinct()
            .OrderBy(manufacturer => manufacturer)
            .ToListAsync();
        model.Implements = await query
            .OrderBy(implement => implement.Name)
            .Select(implement => new ImplementListItemViewModel
            {
                Id = implement.Id,
                Name = implement.Name,
                Category = implement.Category,
                Manufacturer = implement.Manufacturer,
                Model = implement.Model,
                SerialNumber = implement.SerialNumber,
                PropertyName = implement.Property.Name,
                Status = implement.Status,
                IsAssigned = implement.Assignments.Any(assignment => assignment.EndedAt == null)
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
        return View(new ImplementCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ImplementCreateViewModel input)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        if (!await IsOwnedPropertyAsync(input.PropertyId, ownerUserId))
        {
            ModelState.AddModelError(nameof(input.PropertyId), "Selecione uma propriedade sua.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        var serialNumber = NormalizeOptional(input.SerialNumber);
        if (serialNumber is not null
            && await SerialNumberExistsAsync(input.PropertyId, serialNumber))
        {
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        var implement = new Implement
        {
            Name = input.Name.Trim(),
            Category = input.Category.Trim(),
            Manufacturer = NormalizeOptional(input.Manufacturer),
            Model = NormalizeOptional(input.Model),
            SerialNumber = serialNumber,
            PropertyId = input.PropertyId,
            Status = input.Status,
            Notes = NormalizeOptional(input.Notes),
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Implements.Add(implement);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        return RedirectToAction(nameof(Details), new { id = implement.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.Implements
            .AsNoTracking()
            .Where(implement => implement.Id == id && implement.Property.OwnerUserId == ownerUserId)
            .Select(implement => new ImplementDetailsViewModel
            {
                Id = implement.Id,
                Name = implement.Name,
                Category = implement.Category,
                Manufacturer = implement.Manufacturer,
                Model = implement.Model,
                SerialNumber = implement.SerialNumber,
                PropertyId = implement.PropertyId,
                PropertyName = implement.Property.Name,
                Status = implement.Status,
                Notes = implement.Notes,
                CreatedAt = implement.CreatedAt,
                UpdatedAt = implement.UpdatedAt
            })
            .SingleOrDefaultAsync();

        if (model is null)
        {
            return NotFound();
        }

        model.Assignments = (await dbContext.TractorImplementAssignments
            .AsNoTracking()
            .Where(assignment => assignment.ImplementId == id
                && assignment.Property.OwnerUserId == ownerUserId)
            .Select(assignment => new EquipmentAssignmentHistoryViewModel
            {
                Id = assignment.Id,
                OtherEquipmentId = assignment.TractorId,
                OtherEquipmentName = assignment.Tractor.Name,
                StartedAt = assignment.StartedAt,
                EndedAt = assignment.EndedAt,
                Notes = assignment.Notes
            })
            .ToListAsync())
            .OrderByDescending(assignment => assignment.StartedAt)
            .ToList();

        model.Maintenances = await dbContext.EquipmentMaintenances
            .AsNoTracking()
            .Where(maintenance => maintenance.ImplementId == id
                && maintenance.Property.OwnerUserId == ownerUserId)
            .OrderByDescending(maintenance => maintenance.MaintainedOn)
            .Select(maintenance => new EquipmentMaintenanceListItemViewModel
            {
                Id = maintenance.Id,
                EquipmentKind = EquipmentKind.Implement,
                EquipmentId = id,
                EquipmentName = maintenance.Implement!.Name,
                PropertyName = maintenance.Property.Name,
                MaintenanceType = maintenance.MaintenanceType,
                MaintainedOn = maintenance.MaintainedOn,
                Description = maintenance.Description,
                Cost = maintenance.Cost,
                HourMeter = maintenance.HourMeter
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

        var implement = await GetOwnedImplementAsync(id, ownerUserId);
        if (implement is null)
        {
            return NotFound();
        }

        await PopulatePropertiesAsync(ownerUserId);
        return View(ToEditViewModel(implement));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ImplementEditViewModel input)
    {
        if (id != input.Id)
        {
            return BadRequest();
        }

        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var implement = await GetOwnedImplementAsync(id, ownerUserId);
        if (implement is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        if (!await IsOwnedPropertyAsync(input.PropertyId, ownerUserId))
        {
            ModelState.AddModelError(nameof(input.PropertyId), "Selecione uma propriedade sua.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        if (input.PropertyId != implement.PropertyId
            && await HasHistoryAsync(implement.Id, ownerUserId))
        {
            ModelState.AddModelError(nameof(input.PropertyId),
                "A propriedade não pode ser alterada após o registro de associações ou manutenções.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        var serialNumber = NormalizeOptional(input.SerialNumber);
        if (serialNumber is not null
            && await SerialNumberExistsAsync(input.PropertyId, serialNumber, implement.Id))
        {
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        implement.Name = input.Name.Trim();
        implement.Category = input.Category.Trim();
        implement.Manufacturer = NormalizeOptional(input.Manufacturer);
        implement.Model = NormalizeOptional(input.Model);
        implement.SerialNumber = serialNumber;
        implement.PropertyId = input.PropertyId;
        implement.Status = input.Status;
        implement.Notes = NormalizeOptional(input.Notes);
        implement.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        return RedirectToAction(nameof(Details), new { id = implement.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var implement = await dbContext.Implements
            .AsNoTracking()
            .Where(item => item.Id == id && item.Property.OwnerUserId == ownerUserId)
            .Select(item => new ImplementDeleteViewModel
            {
                Id = item.Id,
                Name = item.Name,
                PropertyName = item.Property.Name,
                HasHistory = item.Assignments.Any()
                    || item.Maintenances.Any()
                    || item.AgriculturalOperations.Any()
            })
            .SingleOrDefaultAsync();

        return implement is null ? NotFound() : View(implement);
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

        var implement = await GetOwnedImplementAsync(id, ownerUserId);
        if (implement is null)
        {
            return NotFound();
        }

        if (await HasHistoryAsync(implement.Id, ownerUserId))
        {
            ModelState.AddModelError(string.Empty,
                "O implemento possui associações, manutenções ou operações agrícolas registradas e não pode ser excluído.");
            return View("Delete", await ToDeleteViewModelAsync(implement.Id, ownerUserId));
        }

        dbContext.Implements.Remove(implement);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is SqlException { Number: 547 })
        {
            logger.LogWarning(exception,
                "Exclusão do implemento {ImplementId} bloqueada por registros relacionados.",
                implement.Id);
            ModelState.AddModelError(string.Empty,
                "O implemento possui registros relacionados e não pode ser excluído.");
            return View("Delete", await ToDeleteViewModelAsync(implement.Id, ownerUserId));
        }

        TempData["ImplementStatusMessage"] = "O implemento foi excluído.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IReadOnlyList<PropertyOptionViewModel>> GetOwnedPropertiesAsync(
        string ownerUserId) =>
        await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOptionViewModel { Id = property.Id, Name = property.Name })
            .ToListAsync();

    private async Task PopulatePropertiesAsync(string ownerUserId) =>
        ViewBag.Properties = await GetOwnedPropertiesAsync(ownerUserId);

    private Task<bool> IsOwnedPropertyAsync(int propertyId, string ownerUserId) =>
        dbContext.Properties.AnyAsync(property =>
            property.Id == propertyId && property.OwnerUserId == ownerUserId);

    private Task<Implement?> GetOwnedImplementAsync(int id, string ownerUserId) =>
        dbContext.Implements.SingleOrDefaultAsync(implement =>
            implement.Id == id && implement.Property.OwnerUserId == ownerUserId);

    private Task<bool> SerialNumberExistsAsync(
        int propertyId,
        string serialNumber,
        int? exceptId = null) =>
        dbContext.Implements.AnyAsync(implement =>
            implement.PropertyId == propertyId
            && implement.SerialNumber == serialNumber
            && (!exceptId.HasValue || implement.Id != exceptId.Value));

    private async Task<bool> HasHistoryAsync(int implementId, string ownerUserId) =>
        await dbContext.TractorImplementAssignments.AnyAsync(assignment =>
            assignment.ImplementId == implementId && assignment.Property.OwnerUserId == ownerUserId)
        || await dbContext.EquipmentMaintenances.AnyAsync(maintenance =>
            maintenance.ImplementId == implementId && maintenance.Property.OwnerUserId == ownerUserId)
        || await dbContext.AgriculturalOperations.AnyAsync(operation =>
            operation.ImplementId == implementId && operation.OwnerUserId == ownerUserId);

    private async Task<ImplementDeleteViewModel> ToDeleteViewModelAsync(
        int id,
        string ownerUserId) =>
        await dbContext.Implements
            .AsNoTracking()
            .Where(implement => implement.Id == id && implement.Property.OwnerUserId == ownerUserId)
            .Select(implement => new ImplementDeleteViewModel
            {
                Id = implement.Id,
                Name = implement.Name,
                PropertyName = implement.Property.Name,
                HasHistory = implement.Assignments.Any()
                    || implement.Maintenances.Any()
                    || implement.AgriculturalOperations.Any()
            })
            .SingleAsync();

    private static ImplementEditViewModel ToEditViewModel(Implement implement) => new()
    {
        Id = implement.Id,
        PropertyId = implement.PropertyId,
        Name = implement.Name,
        Category = implement.Category,
        Manufacturer = implement.Manufacturer,
        Model = implement.Model,
        SerialNumber = implement.SerialNumber,
        Status = implement.Status,
        Notes = implement.Notes
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
