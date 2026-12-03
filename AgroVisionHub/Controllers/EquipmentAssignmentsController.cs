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
public sealed class EquipmentAssignmentsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(int? tractorId, int? implementId)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = new EquipmentAssignmentCreateViewModel
        {
            TractorId = tractorId ?? 0,
            ImplementId = implementId ?? 0
        };
        await PopulateEquipmentAsync(model, ownerUserId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EquipmentAssignmentCreateViewModel model)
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

        var tractor = await dbContext.Tractors
            .SingleOrDefaultAsync(item =>
                item.Id == model.TractorId && item.Property.OwnerUserId == ownerUserId);
        var implement = await dbContext.Implements
            .SingleOrDefaultAsync(item =>
                item.Id == model.ImplementId && item.Property.OwnerUserId == ownerUserId);

        if (tractor is null || implement is null)
        {
            ModelState.AddModelError(string.Empty,
                "Selecione equipamentos pertencentes a propriedades suas.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        if (tractor.PropertyId != implement.PropertyId)
        {
            ModelState.AddModelError(string.Empty,
                "O trator e o implemento devem pertencer à mesma propriedade.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        if (tractor.Status != EquipmentStatus.Active
            || implement.Status != EquipmentStatus.Active)
        {
            ModelState.AddModelError(string.Empty,
                "Somente equipamentos ativos podem iniciar uma associação.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        var hasActiveAssignment = await dbContext.TractorImplementAssignments
            .AnyAsync(assignment =>
                assignment.ImplementId == implement.Id && assignment.EndedAt == null);
        if (hasActiveAssignment)
        {
            ModelState.AddModelError(nameof(model.ImplementId),
                "Esse implemento já possui uma associação ativa. Encerre-a antes de associá-lo novamente.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        var assignment = new TractorImplementAssignment
        {
            PropertyId = tractor.PropertyId,
            TractorId = tractor.Id,
            ImplementId = implement.Id,
            StartedAt = DateTimeOffset.UtcNow,
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim()
        };

        dbContext.TractorImplementAssignments.Add(assignment);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            ModelState.AddModelError(nameof(model.ImplementId),
                "Esse implemento já possui uma associação ativa.");
            await PopulateEquipmentAsync(model, ownerUserId);
            return View(model);
        }

        TempData["TractorStatusMessage"] = "A associação entre os equipamentos foi registrada.";
        return RedirectToAction("Details", "Tractors", new { id = tractor.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> End(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var assignment = await dbContext.TractorImplementAssignments
            .SingleOrDefaultAsync(item =>
                item.Id == id && item.Property.OwnerUserId == ownerUserId);
        if (assignment is null)
        {
            return NotFound();
        }

        var endedAt = DateTimeOffset.UtcNow;
        var updatedCount = await dbContext.TractorImplementAssignments
            .Where(item => item.Id == id
                && item.Property.OwnerUserId == ownerUserId
                && item.EndedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.EndedAt, endedAt));
        if (updatedCount == 0)
        {
            return Conflict();
        }

        TempData["TractorStatusMessage"] = "A associação foi encerrada; o histórico foi preservado.";
        return RedirectToAction("Details", "Tractors", new { id = assignment.TractorId });
    }

    private async Task PopulateEquipmentAsync(
        EquipmentAssignmentCreateViewModel model,
        string ownerUserId)
    {
        model.Tractors = await dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Property.OwnerUserId == ownerUserId
                && tractor.Status == EquipmentStatus.Active)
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
                && implement.Status == EquipmentStatus.Active)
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

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
