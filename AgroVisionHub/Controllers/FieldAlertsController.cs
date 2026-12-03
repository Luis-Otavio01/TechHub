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
public sealed class FieldAlertsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    ILogger<FieldAlertsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(FieldAlertIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var alerts = dbContext.FieldAlerts
            .AsNoTracking()
            .Where(alert => alert.OwnerUserId == ownerUserId
                && alert.Property.OwnerUserId == ownerUserId);
        model.OpenCount = await alerts.CountAsync(alert =>
            alert.Status == FieldAlertStatus.Open);
        model.AssignedCount = await alerts.CountAsync(alert =>
            alert.Status == FieldAlertStatus.Assigned);
        model.ResolvedCount = await alerts.CountAsync(alert =>
            alert.Status == FieldAlertStatus.Resolved);

        if (ModelState.IsValid && model.Status.HasValue)
        {
            alerts = alerts.Where(alert => alert.Status == model.Status.Value);
        }

        model.Alerts = (await alerts
            .Select(alert => new FieldAlertListItemViewModel
            {
                Id = alert.Id,
                Title = alert.Title,
                PropertyName = alert.Property.Name,
                FieldName = alert.Field.Name,
                Category = alert.Category,
                Severity = alert.Severity,
                Status = alert.Status,
                ReportedAt = alert.ReportedAt,
                DroneName = alert.DroneAssignments
                    .Select(assignment => assignment.Drone.Name)
                    .FirstOrDefault()
            })
            .ToListAsync())
            .OrderByDescending(alert => alert.ReportedAt)
            .ToList();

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

        var model = new FieldAlertCreateViewModel();
        await PopulateFieldsAsync(model, ownerUserId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FieldAlertCreateViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulateFieldsAsync(model, ownerUserId);
            return View(model);
        }

        var field = await dbContext.Fields
            .SingleOrDefaultAsync(item => item.Id == model.FieldId
                && item.Property.OwnerUserId == ownerUserId);
        if (field is null)
        {
            ModelState.AddModelError(nameof(model.FieldId),
                "Selecione um talhão de uma propriedade sua.");
            await PopulateFieldsAsync(model, ownerUserId);
            return View(model);
        }

        var alert = new FieldAlert
        {
            Title = model.Title.Trim(),
            Description = model.Description.Trim(),
            Category = model.Category,
            Severity = model.Severity,
            Status = FieldAlertStatus.Open,
            ReportedAt = DateTimeOffset.UtcNow,
            PropertyId = field.PropertyId,
            FieldId = field.Id,
            OwnerUserId = ownerUserId
        };

        dbContext.FieldAlerts.Add(alert);
        await dbContext.SaveChangesAsync();

        TempData["FieldAlertStatusMessage"] =
            "Alerta registrado. Ele foi informado manualmente e ainda não tem uma vistoria atribuída.";
        return RedirectToAction(nameof(Details), new { id = alert.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = await LoadDetailsAsync(id, ownerUserId);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Dispatch(int id, DroneDispatchCreateViewModel input)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var alert = await dbContext.FieldAlerts.SingleOrDefaultAsync(item =>
            item.Id == id && item.OwnerUserId == ownerUserId
            && item.Property.OwnerUserId == ownerUserId);
        if (alert is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || alert.Status != FieldAlertStatus.Open)
        {
            return await DetailsWithErrorAsync(
                id,
                ownerUserId,
                alert.Status != FieldAlertStatus.Open
                    ? "Somente alertas abertos podem receber uma nova atribuição."
                    : "Selecione um drone válido.");
        }

        var drone = await dbContext.Drones.SingleOrDefaultAsync(item =>
            item.Id == input.DroneId
            && item.PropertyId == alert.PropertyId
            && item.OwnerUserId == ownerUserId
            && item.Status == EquipmentStatus.Active
            && item.Property.OwnerUserId == ownerUserId);
        if (drone is null)
        {
            return await DetailsWithErrorAsync(
                id,
                ownerUserId,
                "Selecione um drone ativo da mesma propriedade do talhão.");
        }

        if (await dbContext.DroneAlertAssignments.AnyAsync(assignment =>
            assignment.DroneId == drone.Id
            && assignment.PropertyId == alert.PropertyId
            && assignment.OwnerUserId == ownerUserId
            && assignment.CompletedAt == null))
        {
            return await DetailsWithErrorAsync(
                id,
                ownerUserId,
                "Esse drone já está atribuído a uma vistoria em aberto.");
        }

        dbContext.DroneAlertAssignments.Add(new DroneAlertAssignment
        {
            FieldAlert = alert,
            Drone = drone,
            PropertyId = alert.PropertyId,
            OwnerUserId = ownerUserId,
            AssignedAt = DateTimeOffset.UtcNow
        });
        alert.Status = FieldAlertStatus.Assigned;

        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            logger.LogWarning(exception,
                "Atribuição concorrente de drone para o alerta {FieldAlertId}.",
                alert.Id);
            return await DetailsWithErrorAsync(
                id,
                ownerUserId,
                "O drone ou o alerta acabou de receber outra atribuição. Atualize a página.");
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogWarning(exception,
                "O alerta {FieldAlertId} foi atualizado durante a atribuição do drone.",
                alert.Id);
            return await DetailsWithErrorAsync(
                id,
                ownerUserId,
                "O alerta foi alterado por outro usuário. Atualize a página.");
        }

        TempData["FieldAlertStatusMessage"] =
            "Vistoria atribuída. A atribuição não inicia um voo nem envia comandos ao drone.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var alert = await dbContext.FieldAlerts.SingleOrDefaultAsync(item =>
            item.Id == id && item.OwnerUserId == ownerUserId
            && item.Property.OwnerUserId == ownerUserId);
        if (alert is null)
        {
            return NotFound();
        }

        if (alert.Status != FieldAlertStatus.Assigned)
        {
            return await DetailsWithErrorAsync(
                id,
                ownerUserId,
                "Somente um alerta com vistoria atribuída pode ser resolvido.");
        }

        var assignment = await dbContext.DroneAlertAssignments.SingleOrDefaultAsync(item =>
            item.FieldAlertId == alert.Id && item.OwnerUserId == ownerUserId);
        if (assignment is null)
        {
            logger.LogError(
                "O alerta {FieldAlertId} está atribuído, mas não possui registro de atribuição.",
                alert.Id);
            return await DetailsWithErrorAsync(
                id,
                ownerUserId,
                "Não foi possível localizar o registro da atribuição. Contate o suporte.");
        }

        var now = DateTimeOffset.UtcNow;
        alert.Status = FieldAlertStatus.Resolved;
        alert.ResolvedAt = now;
        assignment.CompletedAt = now;
        await dbContext.SaveChangesAsync();

        TempData["FieldAlertStatusMessage"] =
            "Alerta resolvido manualmente. Nenhum dado de voo foi recebido pelo sistema.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateFieldsAsync(
        FieldAlertCreateViewModel model,
        string ownerUserId)
    {
        model.Fields = await dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Property.OwnerUserId == ownerUserId)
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
    }

    private async Task<FieldAlertDetailsViewModel?> LoadDetailsAsync(
        int id,
        string ownerUserId)
    {
        var model = await dbContext.FieldAlerts
            .AsNoTracking()
            .Where(alert => alert.Id == id
                && alert.OwnerUserId == ownerUserId
                && alert.Property.OwnerUserId == ownerUserId)
            .Select(alert => new FieldAlertDetailsViewModel
            {
                Id = alert.Id,
                Title = alert.Title,
                Description = alert.Description,
                PropertyId = alert.PropertyId,
                PropertyName = alert.Property.Name,
                FieldId = alert.FieldId,
                FieldName = alert.Field.Name,
                Category = alert.Category,
                Severity = alert.Severity,
                Status = alert.Status,
                ReportedAt = alert.ReportedAt,
                ResolvedAt = alert.ResolvedAt,
                DroneName = alert.DroneAssignments
                    .Select(assignment => assignment.Drone.Name)
                    .FirstOrDefault(),
                AssignedAt = alert.DroneAssignments
                    .Select(assignment => (DateTimeOffset?)assignment.AssignedAt)
                    .FirstOrDefault(),
                MissionCompletedAt = alert.DroneAssignments
                    .Select(assignment => assignment.CompletedAt)
                    .FirstOrDefault(),
                OperatorNotes = alert.DroneAssignments
                    .Select(assignment => assignment.OperatorNotes)
                    .FirstOrDefault()
            })
            .SingleOrDefaultAsync();

        if (model is not null && model.Status == FieldAlertStatus.Open)
        {
            model.AvailableDrones = await dbContext.Drones
                .AsNoTracking()
                .Where(drone => drone.OwnerUserId == ownerUserId
                    && drone.Property.OwnerUserId == ownerUserId
                    && drone.PropertyId == model.PropertyId
                    && drone.Status == EquipmentStatus.Active
                    && !drone.AlertAssignments.Any(assignment =>
                        assignment.CompletedAt == null))
                .OrderBy(drone => drone.Name)
                .Select(drone => new DroneOptionViewModel
                {
                    Id = drone.Id,
                    Name = drone.Name,
                    Manufacturer = drone.Manufacturer,
                    Model = drone.Model
                })
                .ToListAsync();
        }

        return model;
    }

    private async Task<IActionResult> DetailsWithErrorAsync(
        int id,
        string ownerUserId,
        string message)
    {
        var model = await LoadDetailsAsync(id, ownerUserId);
        if (model is null)
        {
            return NotFound();
        }

        model.ActionError = message;
        return View("Details", model);
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
