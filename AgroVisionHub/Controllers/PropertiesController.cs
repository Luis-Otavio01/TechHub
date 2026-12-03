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
public sealed class PropertiesController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    IRelationshipDependencyChecker dependencyChecker,
    ILogger<PropertiesController> logger) : Controller
{
    public async Task<IActionResult> Index(PropertyIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId);

        if (ModelState.IsValid && !string.IsNullOrWhiteSpace(model.Search))
        {
            var search = model.Search.Trim();
            query = query.Where(property =>
                property.Name.Contains(search) || property.City.Contains(search));
        }

        model.Properties = (await query
            .Select(property => new PropertyListItemViewModel
            {
                Id = property.Id,
                Name = property.Name,
                City = property.City,
                State = property.State,
                TotalAreaHectares = property.TotalAreaHectares,
                CreatedAt = property.CreatedAt
            })
            .ToListAsync())
            .OrderByDescending(property => property.CreatedAt)
            .ToList();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(new PropertyCreateViewModel { OwnerName = user.FullName });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PropertyCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var property = new Property
        {
            Name = model.Name.Trim(),
            OwnerName = model.OwnerName.Trim(),
            City = model.City.Trim(),
            State = model.State.Trim(),
            Country = model.Country.Trim(),
            TotalAreaHectares = model.TotalAreaHectares,
            Latitude = model.Latitude,
            Longitude = model.Longitude,
            CreatedAt = DateTimeOffset.UtcNow,
            OwnerUserId = ownerUserId
        };

        dbContext.Properties.Add(property);
        await dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = property.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.Id == id && property.OwnerUserId == ownerUserId)
            .Select(property => new PropertyDetailsViewModel
            {
                Id = property.Id,
                Name = property.Name,
                OwnerName = property.OwnerName,
                City = property.City,
                State = property.State,
                Country = property.Country,
                TotalAreaHectares = property.TotalAreaHectares,
                Latitude = property.Latitude,
                Longitude = property.Longitude,
                CreatedAt = property.CreatedAt
            })
            .SingleOrDefaultAsync();

        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var property = await dbContext.Properties
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerUserId == ownerUserId);

        return property is null ? NotFound() : View(ToEditViewModel(property));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PropertyEditViewModel model)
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

        var property = await dbContext.Properties
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerUserId == ownerUserId);

        if (property is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        property.Name = model.Name.Trim();
        property.OwnerName = model.OwnerName.Trim();
        property.City = model.City.Trim();
        property.State = model.State.Trim();
        property.Country = model.Country.Trim();
        property.TotalAreaHectares = model.TotalAreaHectares;
        property.Latitude = model.Latitude;
        property.Longitude = model.Longitude;

        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = property.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.Id == id && property.OwnerUserId == ownerUserId)
            .Select(property => new PropertyDeleteViewModel
            {
                Id = property.Id,
                Name = property.Name,
                Location = $"{property.City}, {property.State}, {property.Country}"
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

        var property = await dbContext.Properties
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerUserId == ownerUserId);

        if (property is null)
        {
            return NotFound();
        }

        if (await dependencyChecker.HasDependentsAsync<Property>(property.Id))
        {
            ModelState.AddModelError(string.Empty,
                "A propriedade possui registros relacionados e não pode ser excluída.");
            return View("Delete", new PropertyDeleteViewModel
            {
                Id = property.Id,
                Name = property.Name,
                Location = $"{property.City}, {property.State}, {property.Country}"
            });
        }

        dbContext.Properties.Remove(property);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
            when (exception.GetBaseException() is SqlException { Number: 547 })
        {
            logger.LogWarning(exception,
                "Exclusão de propriedade {PropertyId} bloqueada por registros relacionados.",
                property.Id);
            ModelState.AddModelError(string.Empty,
                "A propriedade possui registros relacionados e não pode ser excluída.");
            return View("Delete", new PropertyDeleteViewModel
            {
                Id = property.Id,
                Name = property.Name,
                Location = $"{property.City}, {property.State}, {property.Country}"
            });
        }

        TempData["PropertyStatusMessage"] = "A propriedade foi excluída.";
        return RedirectToAction(nameof(Index));
    }

    private static PropertyEditViewModel ToEditViewModel(Property property) => new()
    {
        Id = property.Id,
        Name = property.Name,
        OwnerName = property.OwnerName,
        City = property.City,
        State = property.State,
        Country = property.Country,
        TotalAreaHectares = property.TotalAreaHectares,
        Latitude = property.Latitude,
        Longitude = property.Longitude
    };
}
