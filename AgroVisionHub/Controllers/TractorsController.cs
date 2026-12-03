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
public sealed class TractorsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ILogger<TractorsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(TractorIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Property.OwnerUserId == ownerUserId);

        if (ModelState.IsValid)
        {
            if (model.PropertyId.HasValue)
            {
                query = query.Where(tractor => tractor.PropertyId == model.PropertyId.Value);
            }

            if (!string.IsNullOrWhiteSpace(model.Manufacturer))
            {
                var manufacturer = model.Manufacturer.Trim();
                query = query.Where(tractor => tractor.Manufacturer == manufacturer);
            }

            if (model.Status.HasValue)
            {
                query = query.Where(tractor => tractor.Status == model.Status.Value);
            }
        }

        model.Properties = await GetOwnedPropertiesAsync(ownerUserId);
        model.Manufacturers = await dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Property.OwnerUserId == ownerUserId
                && tractor.Manufacturer != null)
            .Select(tractor => tractor.Manufacturer!)
            .Distinct()
            .OrderBy(manufacturer => manufacturer)
            .ToListAsync();
        model.Tractors = await query
            .OrderBy(tractor => tractor.Name)
            .Select(tractor => new TractorListItemViewModel
            {
                Id = tractor.Id,
                Name = tractor.Name,
                Manufacturer = tractor.Manufacturer,
                Model = tractor.Model,
                ManufacturingYear = tractor.ManufacturingYear,
                SerialNumber = tractor.SerialNumber,
                PropertyName = tractor.Property.Name,
                CurrentHourMeter = tractor.CurrentHourMeter,
                Status = tractor.Status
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
        return View(new TractorCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TractorCreateViewModel input)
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

        var tractor = new Tractor
        {
            Name = input.Name.Trim(),
            Manufacturer = NormalizeOptional(input.Manufacturer),
            Model = NormalizeOptional(input.Model),
            ManufacturingYear = input.ManufacturingYear,
            SerialNumber = serialNumber,
            PropertyId = input.PropertyId,
            CurrentHourMeter = input.CurrentHourMeter,
            Status = input.Status,
            Notes = NormalizeOptional(input.Notes),
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Tractors.Add(tractor);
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

        return RedirectToAction(nameof(Details), new { id = tractor.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Id == id && tractor.Property.OwnerUserId == ownerUserId)
            .Select(tractor => new TractorDetailsViewModel
            {
                Id = tractor.Id,
                Name = tractor.Name,
                Manufacturer = tractor.Manufacturer,
                Model = tractor.Model,
                ManufacturingYear = tractor.ManufacturingYear,
                SerialNumber = tractor.SerialNumber,
                PropertyId = tractor.PropertyId,
                PropertyName = tractor.Property.Name,
                CurrentHourMeter = tractor.CurrentHourMeter,
                Status = tractor.Status,
                Notes = tractor.Notes,
                CreatedAt = tractor.CreatedAt,
                UpdatedAt = tractor.UpdatedAt
            })
            .SingleOrDefaultAsync();

        if (model is null)
        {
            return NotFound();
        }

        model.Assignments = (await dbContext.TractorImplementAssignments
            .AsNoTracking()
            .Where(assignment => assignment.TractorId == id
                && assignment.Property.OwnerUserId == ownerUserId)
            .Select(assignment => new EquipmentAssignmentHistoryViewModel
            {
                Id = assignment.Id,
                OtherEquipmentId = assignment.ImplementId,
                OtherEquipmentName = assignment.Implement.Name,
                StartedAt = assignment.StartedAt,
                EndedAt = assignment.EndedAt,
                Notes = assignment.Notes
            })
            .ToListAsync())
            .OrderByDescending(assignment => assignment.StartedAt)
            .ToList();

        model.Maintenances = await dbContext.EquipmentMaintenances
            .AsNoTracking()
            .Where(maintenance => maintenance.TractorId == id
                && maintenance.Property.OwnerUserId == ownerUserId)
            .OrderByDescending(maintenance => maintenance.MaintainedOn)
            .Select(maintenance => new EquipmentMaintenanceListItemViewModel
            {
                Id = maintenance.Id,
                EquipmentKind = EquipmentKind.Tractor,
                EquipmentId = id,
                EquipmentName = maintenance.Tractor!.Name,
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

        var tractor = await GetOwnedTractorAsync(id, ownerUserId);
        if (tractor is null)
        {
            return NotFound();
        }

        await PopulatePropertiesAsync(ownerUserId);
        return View(ToEditViewModel(tractor));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TractorEditViewModel input)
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

        var tractor = await GetOwnedTractorAsync(id, ownerUserId);
        if (tractor is null)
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

        if (input.PropertyId != tractor.PropertyId
            && await HasHistoryAsync(tractor.Id, ownerUserId))
        {
            ModelState.AddModelError(nameof(input.PropertyId),
                "A propriedade não pode ser alterada após o registro de associações ou manutenções.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        var serialNumber = NormalizeOptional(input.SerialNumber);
        if (serialNumber is not null
            && await SerialNumberExistsAsync(input.PropertyId, serialNumber, tractor.Id))
        {
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            await PopulatePropertiesAsync(ownerUserId);
            return View(input);
        }

        tractor.Name = input.Name.Trim();
        tractor.Manufacturer = NormalizeOptional(input.Manufacturer);
        tractor.Model = NormalizeOptional(input.Model);
        tractor.ManufacturingYear = input.ManufacturingYear;
        tractor.SerialNumber = serialNumber;
        tractor.PropertyId = input.PropertyId;
        tractor.CurrentHourMeter = input.CurrentHourMeter;
        tractor.Status = input.Status;
        tractor.Notes = NormalizeOptional(input.Notes);
        tractor.UpdatedAt = DateTimeOffset.UtcNow;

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

        return RedirectToAction(nameof(Details), new { id = tractor.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var tractor = await dbContext.Tractors
            .AsNoTracking()
            .Where(item => item.Id == id && item.Property.OwnerUserId == ownerUserId)
            .Select(item => new TractorDeleteViewModel
            {
                Id = item.Id,
                Name = item.Name,
                PropertyName = item.Property.Name,
                HasHistory = item.Assignments.Any()
                    || item.Maintenances.Any()
                    || item.AgriculturalOperations.Any()
            })
            .SingleOrDefaultAsync();

        return tractor is null ? NotFound() : View(tractor);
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

        var tractor = await GetOwnedTractorAsync(id, ownerUserId);
        if (tractor is null)
        {
            return NotFound();
        }

        if (await HasHistoryAsync(tractor.Id, ownerUserId))
        {
            ModelState.AddModelError(string.Empty,
                "O trator possui associações, manutenções ou operações agrícolas registradas e não pode ser excluído.");
            return View("Delete", await ToDeleteViewModelAsync(tractor.Id, ownerUserId));
        }

        dbContext.Tractors.Remove(tractor);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is SqlException { Number: 547 })
        {
            logger.LogWarning(exception,
                "Exclusão do trator {TractorId} bloqueada por registros relacionados.",
                tractor.Id);
            ModelState.AddModelError(string.Empty,
                "O trator possui registros relacionados e não pode ser excluído.");
            return View("Delete", await ToDeleteViewModelAsync(tractor.Id, ownerUserId));
        }

        TempData["TractorStatusMessage"] = "O trator foi excluído.";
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

    private Task<Tractor?> GetOwnedTractorAsync(int id, string ownerUserId) =>
        dbContext.Tractors.SingleOrDefaultAsync(tractor =>
            tractor.Id == id && tractor.Property.OwnerUserId == ownerUserId);

    private Task<bool> SerialNumberExistsAsync(int propertyId, string serialNumber, int? exceptId = null) =>
        dbContext.Tractors.AnyAsync(tractor =>
            tractor.PropertyId == propertyId
            && tractor.SerialNumber == serialNumber
            && (!exceptId.HasValue || tractor.Id != exceptId.Value));

    private async Task<bool> HasHistoryAsync(int tractorId, string ownerUserId) =>
        await dbContext.TractorImplementAssignments.AnyAsync(assignment =>
            assignment.TractorId == tractorId && assignment.Property.OwnerUserId == ownerUserId)
        || await dbContext.EquipmentMaintenances.AnyAsync(maintenance =>
            maintenance.TractorId == tractorId && maintenance.Property.OwnerUserId == ownerUserId)
        || await dbContext.AgriculturalOperations.AnyAsync(operation =>
            operation.TractorId == tractorId && operation.OwnerUserId == ownerUserId);

    private async Task<TractorDeleteViewModel> ToDeleteViewModelAsync(int id, string ownerUserId) =>
        await dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Id == id && tractor.Property.OwnerUserId == ownerUserId)
            .Select(tractor => new TractorDeleteViewModel
            {
                Id = tractor.Id,
                Name = tractor.Name,
                PropertyName = tractor.Property.Name,
                HasHistory = tractor.Assignments.Any()
                    || tractor.Maintenances.Any()
                    || tractor.AgriculturalOperations.Any()
            })
            .SingleAsync();

    private static TractorEditViewModel ToEditViewModel(Tractor tractor) => new()
    {
        Id = tractor.Id,
        PropertyId = tractor.PropertyId,
        Name = tractor.Name,
        Manufacturer = tractor.Manufacturer,
        Model = tractor.Model,
        ManufacturingYear = tractor.ManufacturingYear,
        SerialNumber = tractor.SerialNumber,
        CurrentHourMeter = tractor.CurrentHourMeter,
        Status = tractor.Status,
        Notes = tractor.Notes
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
