using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.Services.Geospatial;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class MapsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? propertyId, int? fieldId)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var propertiesQuery = dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId);
        if (propertyId.HasValue)
        {
            var hasProperty = await propertiesQuery.AnyAsync(property => property.Id == propertyId);
            if (!hasProperty)
            {
                return NotFound();
            }
        }

        var model = new FarmMapViewModel
        {
            PropertyId = propertyId,
            FieldId = fieldId,
            Properties = await propertiesQuery
                .OrderBy(property => property.Name)
                .Select(property => new PropertyOptionViewModel
                {
                    Id = property.Id,
                    Name = property.Name
                })
                .ToListAsync(),
            PropertyFeatures = await propertiesQuery
                .Where(property => !propertyId.HasValue || property.Id == propertyId.Value)
                .Select(property => new MapPropertyFeatureViewModel
                {
                    Id = property.Id,
                    Name = property.Name,
                    City = property.City,
                    State = property.State,
                    Latitude = property.Latitude,
                    Longitude = property.Longitude
                })
                .ToListAsync()
        };

        var fieldsQuery = dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Property.OwnerUserId == ownerUserId);
        if (propertyId.HasValue)
        {
            fieldsQuery = fieldsQuery.Where(field => field.PropertyId == propertyId.Value);
        }

        model.Fields = await fieldsQuery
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

        if (fieldId.HasValue)
        {
            var selectedFieldExists = await fieldsQuery.AnyAsync(field => field.Id == fieldId);
            if (!selectedFieldExists)
            {
                return NotFound();
            }

            fieldsQuery = fieldsQuery.Where(field => field.Id == fieldId.Value);
        }

        var fieldFeatures = await fieldsQuery
            .Select(field => new MapFieldFeatureViewModel
            {
                Id = field.Id,
                PropertyId = field.PropertyId,
                Name = field.Name,
                PropertyName = field.Property.Name,
                AreaHectares = field.AreaHectares,
                Latitude = field.Latitude,
                Longitude = field.Longitude,
                BoundaryCoordinates = field.BoundaryCoordinates,
                OperationCount = field.AgriculturalOperations.Count(operation =>
                    operation.OwnerUserId == ownerUserId
                    && operation.Status == AgriculturalOperationStatus.Confirmed),
                SoilType = field.SoilType,
                CropType = field.CropType,
                PlantingDate = field.PlantingDate,
                ExpectedHarvestDate = field.ExpectedHarvestDate,
                OpenAlertCount = field.Alerts.Count(alert =>
                    alert.OwnerUserId == ownerUserId
                    && alert.Status == FieldAlertStatus.Open),
                AssignedAlertCount = field.Alerts.Count(alert =>
                    alert.OwnerUserId == ownerUserId
                    && alert.Status == FieldAlertStatus.Assigned)
            })
            .ToListAsync();
        model.FieldFeatures = fieldFeatures
            .Select(field => new MapFieldFeatureViewModel
            {
                Id = field.Id,
                PropertyId = field.PropertyId,
                Name = field.Name,
                PropertyName = field.PropertyName,
                AreaHectares = field.AreaHectares,
                CalculatedAreaHectares = GeoJsonAreaCalculator.CalculateHectares(field.BoundaryCoordinates),
                Latitude = field.Latitude,
                Longitude = field.Longitude,
                BoundaryCoordinates = field.BoundaryCoordinates,
                OperationCount = field.OperationCount,
                SoilType = field.SoilType,
                CropType = field.CropType,
                PlantingDate = field.PlantingDate,
                ExpectedHarvestDate = field.ExpectedHarvestDate,
                OpenAlertCount = field.OpenAlertCount,
                AssignedAlertCount = field.AssignedAlertCount
            })
            .ToList();

        if (fieldId.HasValue)
        {
            model.RelatedOperations = await dbContext.AgriculturalOperations
                .AsNoTracking()
                .Where(operation => operation.FieldId == fieldId.Value
                    && operation.OwnerUserId == ownerUserId
                    && operation.Property.OwnerUserId == ownerUserId)
                .OrderByDescending(operation => operation.OperationDate)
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
        }

        model.PropertyName = model.PropertyId.HasValue
            ? model.Properties.Single(property => property.Id == model.PropertyId.Value).Name
            : null;
        return View(model);
    }
}
