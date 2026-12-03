using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

public class HomeController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    [Authorize]
    public async Task<IActionResult> Index()
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var properties = dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId);
        var fields = dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Property.OwnerUserId == ownerUserId);
        var tractors = dbContext.Tractors
            .AsNoTracking()
            .Where(tractor => tractor.Property.OwnerUserId == ownerUserId);
        var implements = dbContext.Implements
            .AsNoTracking()
            .Where(implement => implement.Property.OwnerUserId == ownerUserId);

        // Todos os indicadores são consultados no banco e limitados às propriedades do produtor.
        var propertyCount = await properties.CountAsync();
        var fieldCount = await fields.CountAsync();
        var totalArea = await fields
            .Select(field => (decimal?)field.AreaHectares)
            .SumAsync() ?? 0m;
        var fieldsByCrop = await fields
            .GroupBy(field => field.CropType)
            .Select(group => new CropCountViewModel
            {
                CropType = group.Key,
                Count = group.Count()
            })
            .OrderByDescending(group => group.Count)
            .ThenBy(group => group.CropType)
            .ToListAsync();
        var fieldsByProperty = await properties
            .OrderBy(property => property.Name)
            .Select(property => new PropertyFieldCountViewModel
            {
                PropertyName = property.Name,
                FieldCount = property.Fields.Count()
            })
            .ToListAsync();
        var tractorCount = await tractors.CountAsync();
        var implementCount = await implements.CountAsync();
        var activeEquipmentCount =
            await tractors.CountAsync(tractor => tractor.Status == Models.Entities.EquipmentStatus.Active)
            + await implements.CountAsync(implement => implement.Status == Models.Entities.EquipmentStatus.Active);
        var equipmentUnderMaintenanceCount =
            await tractors.CountAsync(tractor =>
                tractor.Status == Models.Entities.EquipmentStatus.UnderMaintenance)
            + await implements.CountAsync(implement =>
                implement.Status == Models.Entities.EquipmentStatus.UnderMaintenance);
        var products = dbContext.AgriculturalProducts
            .AsNoTracking()
            .Where(product => product.OwnerUserId == ownerUserId);
        var stockLots = dbContext.StockLots
            .AsNoTracking()
            .Where(lot => lot.OwnerUserId == ownerUserId
                && lot.Property.OwnerUserId == ownerUserId);
        var today = DateOnly.FromDateTime(DateTime.Today);
        var nearExpiryLimit = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        var confirmedOperations = dbContext.AgriculturalOperations
            .AsNoTracking()
            .Where(operation => operation.OwnerUserId == ownerUserId
                && operation.Property.OwnerUserId == ownerUserId
                && operation.Status == Models.Entities.AgriculturalOperationStatus.Confirmed);

        var productCount = await products.CountAsync();
        var stockLotsWithBalanceCount = await stockLots.CountAsync(lot => lot.AvailableQuantity > 0);
        var lowStockLotCount = await stockLots.CountAsync(
            lot => lot.AvailableQuantity <= lot.MinimumQuantity);
        var nearExpiryStockLotCount = await stockLots.CountAsync(lot =>
            lot.AvailableQuantity > 0
            && lot.ExpiresOn.HasValue
            && lot.ExpiresOn.Value >= today
            && lot.ExpiresOn.Value <= nearExpiryLimit);
        var confirmedOperationCount = await confirmedOperations.CountAsync();
        var treatedAreaHectares = await confirmedOperations
            .Select(operation => (decimal?)operation.AreaTreatedHectares)
            .SumAsync() ?? 0m;
        var recentOperations = (await confirmedOperations
            .Take(100)
            .Select(operation => new
            {
                operation.Id,
                PropertyName = operation.Property.Name,
                FieldName = operation.Field.Name,
                ProductName = operation.Product.Name,
                operation.AreaTreatedHectares,
                operation.OperationDate,
                operation.Status,
                operation.ConfirmedAt
            })
            .ToListAsync())
            .OrderByDescending(operation => operation.ConfirmedAt)
            .Take(5)
            .Select(operation => new AgriculturalOperationDashboardItemViewModel
            {
                Id = operation.Id,
                PropertyName = operation.PropertyName,
                FieldName = operation.FieldName,
                ProductName = operation.ProductName,
                AreaTreatedHectares = operation.AreaTreatedHectares,
                OperationDate = operation.OperationDate,
                Status = operation.Status
            })
            .ToList();
        var operationsByProperty = await properties
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOperationSummaryViewModel
            {
                PropertyName = property.Name,
                ConfirmedOperationCount = property.AgriculturalOperations.Count(operation =>
                    operation.OwnerUserId == ownerUserId
                    && operation.Status == Models.Entities.AgriculturalOperationStatus.Confirmed),
                TreatedAreaHectares = property.AgriculturalOperations
                    .Where(operation => operation.OwnerUserId == ownerUserId
                        && operation.Status == Models.Entities.AgriculturalOperationStatus.Confirmed)
                    .Select(operation => (decimal?)operation.AreaTreatedHectares)
                    .Sum() ?? 0m
            })
            .ToListAsync();
        var drones = dbContext.Drones
            .AsNoTracking()
            .Where(drone => drone.OwnerUserId == ownerUserId
                && drone.Property.OwnerUserId == ownerUserId);
        var fieldAlerts = dbContext.FieldAlerts
            .AsNoTracking()
            .Where(alert => alert.OwnerUserId == ownerUserId
                && alert.Property.OwnerUserId == ownerUserId);
        var droneCount = await drones.CountAsync();
        var availableDroneCount = await drones.CountAsync(drone =>
            drone.Status == Models.Entities.EquipmentStatus.Active
            && !drone.AlertAssignments.Any(assignment => assignment.CompletedAt == null));
        var openFieldAlertCount = await fieldAlerts.CountAsync(alert =>
            alert.Status == Models.Entities.FieldAlertStatus.Open);
        var assignedFieldAlertCount = await fieldAlerts.CountAsync(alert =>
            alert.Status == Models.Entities.FieldAlertStatus.Assigned);
        var recentFieldAlerts = (await fieldAlerts
            .Take(100)
            .Select(alert => new FieldAlertDashboardItemViewModel
            {
                Id = alert.Id,
                Title = alert.Title,
                PropertyName = alert.Property.Name,
                FieldName = alert.Field.Name,
                Severity = alert.Severity,
                Status = alert.Status,
                ReportedAt = alert.ReportedAt
            })
            .ToListAsync())
            .OrderByDescending(alert => alert.ReportedAt)
            .Take(5)
            .ToList();

        return View(new HomeDashboardViewModel
        {
            PropertyCount = propertyCount,
            FieldCount = fieldCount,
            TotalFieldAreaHectares = totalArea,
            FieldsByCrop = fieldsByCrop,
            FieldsByProperty = fieldsByProperty,
            TractorCount = tractorCount,
            ImplementCount = implementCount,
            ActiveEquipmentCount = activeEquipmentCount,
            EquipmentUnderMaintenanceCount = equipmentUnderMaintenanceCount,
            AgriculturalProductCount = productCount,
            StockLotsWithBalanceCount = stockLotsWithBalanceCount,
            LowStockLotCount = lowStockLotCount,
            NearExpiryStockLotCount = nearExpiryStockLotCount,
            ConfirmedAgriculturalOperationCount = confirmedOperationCount,
            TreatedAreaHectares = treatedAreaHectares,
            RecentOperations = recentOperations,
            OperationsByProperty = operationsByProperty,
            DroneCount = droneCount,
            AvailableDroneCount = availableDroneCount,
            OpenFieldAlertCount = openFieldAlertCount,
            AssignedFieldAlertCount = assignedFieldAlertCount,
            RecentFieldAlerts = recentFieldAlerts
        });
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
