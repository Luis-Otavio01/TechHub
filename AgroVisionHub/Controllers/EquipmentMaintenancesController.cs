using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.ViewModels;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class EquipmentMaintenancesController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    private static readonly Expression<Func<EquipmentMaintenance, EquipmentMaintenanceListItemViewModel>>
        MaintenanceListProjection = maintenance => new EquipmentMaintenanceListItemViewModel
        {
            Id = maintenance.Id,
            EquipmentKind = maintenance.TractorId.HasValue
                ? EquipmentKind.Tractor
                : EquipmentKind.Implement,
            EquipmentId = maintenance.TractorId ?? maintenance.ImplementId!.Value,
            EquipmentName = maintenance.Tractor != null
                ? maintenance.Tractor.Name
                : maintenance.Implement!.Name,
            PropertyName = maintenance.Property.Name,
            MaintenanceType = maintenance.MaintenanceType,
            MaintainedOn = maintenance.MaintainedOn,
            Description = maintenance.Description,
            Cost = maintenance.Cost,
            HourMeter = maintenance.HourMeter
        };

    [HttpGet]
    public async Task<IActionResult> Index(EquipmentMaintenanceIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = dbContext.EquipmentMaintenances
            .AsNoTracking()
            .Where(maintenance => maintenance.Property.OwnerUserId == ownerUserId);

        if (ModelState.IsValid)
        {
            if (model.PropertyId.HasValue)
            {
                query = query.Where(maintenance => maintenance.PropertyId == model.PropertyId.Value);
            }

            if (model.MaintenanceType.HasValue)
            {
                query = query.Where(maintenance =>
                    maintenance.MaintenanceType == model.MaintenanceType.Value);
            }

            if (model.EquipmentKind == EquipmentKind.Tractor)
            {
                query = query.Where(maintenance => maintenance.TractorId.HasValue);
            }
            else if (model.EquipmentKind == EquipmentKind.Implement)
            {
                query = query.Where(maintenance => maintenance.ImplementId.HasValue);
            }
        }

        model.Properties = await GetOwnedPropertiesAsync(ownerUserId);
        model.Maintenances = await query
            .OrderByDescending(maintenance => maintenance.MaintainedOn)
            .Select(MaintenanceListProjection)
            .ToListAsync();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? propertyId, string? selectedEquipment)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = new EquipmentMaintenanceCreateViewModel
        {
            PropertyId = propertyId ?? 0,
            SelectedEquipment = selectedEquipment ?? string.Empty
        };
        await PopulateEquipmentAsync(model, ownerUserId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EquipmentMaintenanceCreateViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        if (!TryParseEquipmentSelection(model.SelectedEquipment, out var equipmentKind, out var equipmentId))
        {
            ModelState.AddModelError(nameof(model.SelectedEquipment), "Selecione um equipamento válido.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        if (equipmentKind == EquipmentKind.Implement && model.HourMeter.HasValue)
        {
            ModelState.AddModelError(nameof(model.HourMeter),
                "O horímetro só pode ser informado para manutenção de trator.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        var property = await dbContext.Properties
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.Id == model.PropertyId && item.OwnerUserId == ownerUserId);
        if (property is null)
        {
            ModelState.AddModelError(nameof(model.PropertyId), "Selecione uma propriedade sua.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        int? tractorId = null;
        int? implementId = null;
        if (equipmentKind == EquipmentKind.Tractor)
        {
            var tractor = await dbContext.Tractors
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.Id == equipmentId
                    && item.PropertyId == property.Id
                    && item.Property.OwnerUserId == ownerUserId);
            if (tractor is null)
            {
                ModelState.AddModelError(nameof(model.SelectedEquipment),
                    "Selecione um trator pertencente à propriedade escolhida.");
                await PopulateEquipmentAsync(model, ownerUserId);
                return View(model);
            }

            tractorId = tractor.Id;
        }
        else
        {
            var implement = await dbContext.Implements
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.Id == equipmentId
                    && item.PropertyId == property.Id
                    && item.Property.OwnerUserId == ownerUserId);
            if (implement is null)
            {
                ModelState.AddModelError(nameof(model.SelectedEquipment),
                    "Selecione um implemento pertencente à propriedade escolhida.");
                await PopulateEquipmentAsync(model, ownerUserId);
                return View(model);
            }

            implementId = implement.Id;
        }

        var maintenance = new EquipmentMaintenance
        {
            PropertyId = property.Id,
            TractorId = tractorId,
            ImplementId = implementId,
            MaintenanceType = model.MaintenanceType,
            MaintainedOn = model.MaintainedOn,
            Description = model.Description.Trim(),
            Cost = model.Cost,
            HourMeter = equipmentKind == EquipmentKind.Tractor ? model.HourMeter : null,
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim()
        };

        dbContext.EquipmentMaintenances.Add(maintenance);
        await dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = maintenance.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.EquipmentMaintenances
            .AsNoTracking()
            .Where(maintenance =>
                maintenance.Id == id && maintenance.Property.OwnerUserId == ownerUserId)
            .Select(maintenance => new EquipmentMaintenanceDetailsViewModel
            {
                Id = maintenance.Id,
                EquipmentKind = maintenance.TractorId.HasValue
                    ? EquipmentKind.Tractor
                    : EquipmentKind.Implement,
                EquipmentId = maintenance.TractorId ?? maintenance.ImplementId!.Value,
                EquipmentName = maintenance.Tractor != null
                    ? maintenance.Tractor.Name
                    : maintenance.Implement!.Name,
                PropertyId = maintenance.PropertyId,
                PropertyName = maintenance.Property.Name,
                MaintenanceType = maintenance.MaintenanceType,
                MaintainedOn = maintenance.MaintainedOn,
                Description = maintenance.Description,
                Cost = maintenance.Cost,
                HourMeter = maintenance.HourMeter,
                Notes = maintenance.Notes
            })
            .SingleOrDefaultAsync();

        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public async Task<IActionResult> History(EquipmentKind equipmentKind, int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!Enum.IsDefined(equipmentKind))
        {
            return BadRequest();
        }

        var header = equipmentKind switch
        {
            EquipmentKind.Tractor => await dbContext.Tractors
                .AsNoTracking()
                .Where(tractor => tractor.Id == id
                    && tractor.Property.OwnerUserId == ownerUserId)
                .Select(tractor => new
                {
                    tractor.Id,
                    tractor.PropertyId,
                    EquipmentName = tractor.Name,
                    PropertyName = tractor.Property.Name
                })
                .SingleOrDefaultAsync(),
            EquipmentKind.Implement => await dbContext.Implements
                .AsNoTracking()
                .Where(implement => implement.Id == id
                    && implement.Property.OwnerUserId == ownerUserId)
                .Select(implement => new
                {
                    implement.Id,
                    implement.PropertyId,
                    EquipmentName = implement.Name,
                    PropertyName = implement.Property.Name
                })
                .SingleOrDefaultAsync(),
            _ => null
        };

        if (header is null)
        {
            return NotFound();
        }

        var query = dbContext.EquipmentMaintenances
            .AsNoTracking()
            .Where(maintenance => maintenance.Property.OwnerUserId == ownerUserId);
        query = equipmentKind == EquipmentKind.Tractor
            ? query.Where(maintenance => maintenance.TractorId == id)
            : query.Where(maintenance => maintenance.ImplementId == id);

        var model = new EquipmentMaintenanceHistoryViewModel
        {
            EquipmentKind = equipmentKind,
            EquipmentId = id,
            PropertyId = header.PropertyId,
            EquipmentName = header.EquipmentName,
            PropertyName = header.PropertyName,
            Maintenances = await query
                .OrderByDescending(maintenance => maintenance.MaintainedOn)
                .Select(MaintenanceListProjection)
                .ToListAsync()
        };

        return View(model);
    }

    private async Task<IReadOnlyList<PropertyOptionViewModel>> GetOwnedPropertiesAsync(
        string ownerUserId) =>
        await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOptionViewModel { Id = property.Id, Name = property.Name })
            .ToListAsync();

    private async Task PopulateEquipmentAsync(
        EquipmentMaintenanceCreateViewModel model,
        string ownerUserId)
    {
        model.Properties = await GetOwnedPropertiesAsync(ownerUserId);
        var tractorOptions = await dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Property.OwnerUserId == ownerUserId)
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
        var implementOptions = await dbContext.Implements
            .AsNoTracking()
            .Where(implement => implement.Property.OwnerUserId == ownerUserId)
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

        model.EquipmentOptions = tractorOptions
            .Concat(implementOptions)
            .OrderBy(option => option.PropertyName)
            .ThenBy(option => option.Kind)
            .ThenBy(option => option.Name)
            .ToList();
    }

    private static bool TryParseEquipmentSelection(
        string value,
        out EquipmentKind equipmentKind,
        out int equipmentId)
    {
        equipmentKind = default;
        equipmentId = 0;
        var parts = value.Split(':', 2);
        if (parts.Length != 2
            || !int.TryParse(parts[0], out var kindValue)
            || !Enum.IsDefined((EquipmentKind)kindValue)
            || !int.TryParse(parts[1], out equipmentId)
            || equipmentId < 1)
        {
            return false;
        }

        equipmentKind = (EquipmentKind)kindValue;
        return true;
    }

}
