using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class DronesController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ILogger<DronesController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DroneIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = dbContext.Drones
            .AsNoTracking()
            .Where(drone => drone.OwnerUserId == ownerUserId
                && drone.Property.OwnerUserId == ownerUserId);

        if (ModelState.IsValid)
        {
            if (model.PropertyId.HasValue)
            {
                query = query.Where(drone => drone.PropertyId == model.PropertyId.Value);
            }

            if (model.Status.HasValue)
            {
                query = query.Where(drone => drone.Status == model.Status.Value);
            }
        }

        model.Properties = await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOptionViewModel
            {
                Id = property.Id,
                Name = property.Name
            })
            .ToListAsync();
        model.Drones = await query
            .OrderBy(drone => drone.Property.Name)
            .ThenBy(drone => drone.Name)
            .Select(drone => new DroneListItemViewModel
            {
                Id = drone.Id,
                Name = drone.Name,
                Manufacturer = drone.Manufacturer,
                Model = drone.Model,
                SerialNumber = drone.SerialNumber,
                PropertyName = drone.Property.Name,
                Status = drone.Status,
                HasOpenAssignment = drone.AlertAssignments.Any(assignment =>
                    assignment.CompletedAt == null)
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

        var model = new DroneCreateViewModel();
        await PopulatePropertiesAsync(model, ownerUserId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DroneCreateViewModel input)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulatePropertiesAsync(input, ownerUserId);
            return View(input);
        }

        var property = await dbContext.Properties
            .SingleOrDefaultAsync(item => item.Id == input.PropertyId
                && item.OwnerUserId == ownerUserId);
        if (property is null)
        {
            ModelState.AddModelError(nameof(input.PropertyId),
                "Selecione uma propriedade sua.");
            await PopulatePropertiesAsync(input, ownerUserId);
            return View(input);
        }

        var serialNumber = NormalizeOptional(input.SerialNumber);
        if (serialNumber is not null
            && await dbContext.Drones.AnyAsync(drone =>
                drone.PropertyId == property.Id
                && drone.SerialNumber == serialNumber))
        {
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            await PopulatePropertiesAsync(input, ownerUserId);
            return View(input);
        }

        var drone = new Drone
        {
            Name = input.Name.Trim(),
            Manufacturer = NormalizeOptional(input.Manufacturer),
            Model = NormalizeOptional(input.Model),
            SerialNumber = serialNumber,
            Notes = NormalizeOptional(input.Notes),
            Status = input.Status,
            CreatedAt = DateTimeOffset.UtcNow,
            PropertyId = property.Id,
            OwnerUserId = ownerUserId
        };

        dbContext.Drones.Add(drone);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            logger.LogWarning(exception,
                "Cadastro do drone na propriedade {PropertyId} encontrou número de série duplicado.",
                property.Id);
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            await PopulatePropertiesAsync(input, ownerUserId);
            return View(input);
        }

        TempData["DroneStatusMessage"] = "Drone cadastrado.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/drones/{id:int}/editar")]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.Drones
            .AsNoTracking()
            .Where(drone => drone.Id == id
                && drone.OwnerUserId == ownerUserId
                && drone.Property.OwnerUserId == ownerUserId)
            .Select(drone => new DroneEditViewModel
            {
                PropertyName = drone.Property.Name,
                Name = drone.Name,
                Manufacturer = drone.Manufacturer,
                Model = drone.Model,
                SerialNumber = drone.SerialNumber,
                Status = drone.Status,
                Notes = drone.Notes
            })
            .SingleOrDefaultAsync();

        return model is null ? NotFound() : View(model);
    }

    [HttpPost("/drones/{id:int}/editar")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DroneEditViewModel input)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var drone = await dbContext.Drones
            .Include(item => item.Property)
            .SingleOrDefaultAsync(item => item.Id == id
                && item.OwnerUserId == ownerUserId
                && item.Property.OwnerUserId == ownerUserId);
        if (drone is null)
        {
            return NotFound();
        }

        input.PropertyName = drone.Property.Name;
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var serialNumber = NormalizeOptional(input.SerialNumber);
        if (serialNumber is not null
            && await dbContext.Drones.AnyAsync(item =>
                item.Id != drone.Id
                && item.PropertyId == drone.PropertyId
                && item.SerialNumber == serialNumber))
        {
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            return View(input);
        }

        drone.Name = input.Name.Trim();
        drone.Manufacturer = NormalizeOptional(input.Manufacturer);
        drone.Model = NormalizeOptional(input.Model);
        drone.SerialNumber = serialNumber;
        drone.Status = input.Status;
        drone.Notes = NormalizeOptional(input.Notes);
        drone.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            logger.LogWarning(exception,
                "Edição do drone {DroneId} encontrou número de série duplicado.",
                drone.Id);
            ModelState.AddModelError(nameof(input.SerialNumber),
                "Esse número de série já está cadastrado nessa propriedade.");
            return View(input);
        }

        TempData["DroneStatusMessage"] = "Drone atualizado com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/drones/{id:int}/excluir")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var drone = await dbContext.Drones
            .SingleOrDefaultAsync(item => item.Id == id
                && item.OwnerUserId == ownerUserId
                && item.Property.OwnerUserId == ownerUserId);
        if (drone is null)
        {
            return NotFound();
        }

        if (await dbContext.DroneAlertAssignments.AnyAsync(assignment =>
                assignment.DroneId == drone.Id
                && assignment.OwnerUserId == ownerUserId))
        {
            TempData["DroneErrorMessage"] =
                "O drone está vinculado a uma ou mais vistorias e não pode ser excluído.";
            return RedirectToAction(nameof(Index));
        }

        dbContext.Drones.Remove(drone);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsForeignKeyViolation(exception))
        {
            logger.LogWarning(exception,
                "Exclusão do drone {DroneId} bloqueada por registros relacionados.",
                drone.Id);
            TempData["DroneErrorMessage"] =
                "O drone está vinculado a registros e não pode ser excluído.";
            return RedirectToAction(nameof(Index));
        }

        TempData["DroneStatusMessage"] = "Drone excluído com sucesso.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulatePropertiesAsync(DroneCreateViewModel model, string ownerUserId)
    {
        model.Properties = await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOptionViewModel
            {
                Id = property.Id,
                Name = property.Name
            })
            .ToListAsync();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 }
        or SqliteException { SqliteExtendedErrorCode: 1555 or 2067 };

    private static bool IsForeignKeyViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 547 }
        or SqliteException { SqliteExtendedErrorCode: 787 };
}
