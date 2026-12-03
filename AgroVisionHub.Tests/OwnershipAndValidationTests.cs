using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Text;
using AgroVisionHub.Controllers;
using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.Services;
using AgroVisionHub.Services.Agriculture;
using AgroVisionHub.Services.Geospatial;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace AgroVisionHub.Tests;

public sealed class OwnershipAndValidationTests
{
    [Fact]
    public void DataControllersRequireAuthorizationAndPostActionsRequireAntiforgery()
    {
        var controllerTypes = new[]
        {
            typeof(AuthController),
            typeof(PropertiesController),
            typeof(FieldsController),
            typeof(TractorsController),
            typeof(ImplementsController),
            typeof(DronesController),
            typeof(FieldAlertsController),
            typeof(EquipmentAssignmentsController),
            typeof(EquipmentMaintenancesController),
            typeof(ReportsController)
        };

        foreach (var controllerType in controllerTypes)
        {
            Assert.NotNull(controllerType.GetCustomAttribute<AuthorizeAttribute>());
            var postActions = controllerType.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(method => method.GetCustomAttribute<HttpPostAttribute>() is not null);

            foreach (var action in postActions)
            {
                Assert.True(
                    action.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>() is not null,
                    $"{controllerType.Name}.{action.Name} must validate antiforgery tokens.");
            }
        }
    }

    [Fact]
    public async Task FieldAlertCreationRejectsAFieldOwnedByAnotherProducer()
    {
        await using var db = CreateContext();
        var (ownedProperty, foreignProperty) = await SeedPropertiesAsync(db);
        var foreignField = new Field
        {
            Name = "Talhão externo",
            Code = "EXT-1",
            CropType = "Soja",
            AreaHectares = 12,
            PropertyId = foreignProperty.Id,
            Property = foreignProperty
        };
        db.Fields.Add(foreignField);
        await db.SaveChangesAsync();

        var controller = CreateFieldAlertsController(db, "producer-a");
        var result = await controller.Create(new FieldAlertCreateViewModel
        {
            FieldId = foreignField.Id,
            Title = "Observação enviada por teste",
            Description = "A observação não deve ser gravada.",
            Category = FieldAlertCategory.Other,
            Severity = FieldAlertSeverity.Low
        });

        Assert.IsType<ViewResult>(result);
        Assert.False(controller.ModelState.IsValid);
        Assert.Empty(await db.FieldAlerts.ToListAsync());
    }

    [Fact]
    public async Task DroneAssignmentRejectsEquipmentFromAnotherProducer()
    {
        await using var db = CreateContext();
        var (ownedProperty, foreignProperty) = await SeedPropertiesAsync(db);
        var ownedField = new Field
        {
            Name = "Talhão próprio",
            Code = "OWN-1",
            CropType = "Milho",
            AreaHectares = 8,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty
        };
        var foreignDrone = new Drone
        {
            Name = "Drone de outro produtor",
            PropertyId = foreignProperty.Id,
            Property = foreignProperty,
            OwnerUserId = "producer-b",
            Status = EquipmentStatus.Active
        };
        db.AddRange(ownedField, foreignDrone);
        await db.SaveChangesAsync();

        var alert = new FieldAlert
        {
            Title = "Ocorrência observada",
            Description = "Registro de teste.",
            Category = FieldAlertCategory.Other,
            Severity = FieldAlertSeverity.Medium,
            Status = FieldAlertStatus.Open,
            ReportedAt = DateTimeOffset.UtcNow,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty,
            FieldId = ownedField.Id,
            Field = ownedField,
            OwnerUserId = "producer-a"
        };
        db.FieldAlerts.Add(alert);
        await db.SaveChangesAsync();

        var controller = CreateFieldAlertsController(db, "producer-a");
        var result = await controller.Dispatch(
            alert.Id,
            new DroneDispatchCreateViewModel { DroneId = foreignDrone.Id });

        Assert.IsType<ViewResult>(result);
        Assert.Equal(FieldAlertStatus.Open,
            (await db.FieldAlerts.SingleAsync(item => item.Id == alert.Id)).Status);
        Assert.Empty(await db.DroneAlertAssignments.ToListAsync());
    }

    [Fact]
    public async Task DroneAssignmentCreatesOneManualVistoriaForOwnedAlert()
    {
        await using var db = CreateContext();
        var (ownedProperty, _) = await SeedPropertiesAsync(db);
        var field = new Field
        {
            Name = "Talhão monitorado",
            Code = "MON-1",
            CropType = "Milho",
            AreaHectares = 6,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty
        };
        var drone = new Drone
        {
            Name = "Drone cadastrado",
            PropertyId = ownedProperty.Id,
            Property = ownedProperty,
            OwnerUserId = "producer-a",
            Status = EquipmentStatus.Active
        };
        db.AddRange(field, drone);
        await db.SaveChangesAsync();

        var alert = new FieldAlert
        {
            Title = "Observação da equipe",
            Description = "Registro manual para teste.",
            Category = FieldAlertCategory.Other,
            Severity = FieldAlertSeverity.Medium,
            Status = FieldAlertStatus.Open,
            ReportedAt = DateTimeOffset.UtcNow,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty,
            FieldId = field.Id,
            Field = field,
            OwnerUserId = "producer-a"
        };
        db.FieldAlerts.Add(alert);
        await db.SaveChangesAsync();

        var controller = CreateFieldAlertsController(db, "producer-a");
        var result = await controller.Dispatch(
            alert.Id,
            new DroneDispatchCreateViewModel { DroneId = drone.Id });

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(FieldAlertStatus.Assigned,
            (await db.FieldAlerts.SingleAsync(item => item.Id == alert.Id)).Status);
        var assignment = await db.DroneAlertAssignments.SingleAsync();
        Assert.Equal(drone.Id, assignment.DroneId);
        Assert.Null(assignment.CompletedAt);
    }

    [Fact]
    public void SensitiveAuthenticationPostsUseRateLimitPolicies()
    {
        AssertRateLimitPolicy(nameof(AuthController.Register), "auth-registration");
        AssertRateLimitPolicy(nameof(AuthController.Login), "auth-login");
        AssertRateLimitPolicy(nameof(AuthController.ForgotPassword), "auth-recovery");
        Assert.DoesNotContain(
            typeof(AuthController).GetMethods(BindingFlags.Instance | BindingFlags.Public),
            method => method.Name == "VerifyTwoFactor");
    }

    [Fact]
    public void EmailConfirmationActionsAreRemoved()
    {
        var actionNames = typeof(AuthController)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Select(method => method.Name);

        Assert.DoesNotContain(
            actionNames,
            name => name is "ConfirmEmail" or "ConfirmEmailPost" or "ResendConfirmation");
    }

    [Fact]
    public async Task OperationsCsv_IsOwnerScopedAndNeutralizesSpreadsheetFormulas()
    {
        await using var db = CreateContext();
        var (ownedProperty, foreignProperty) = await SeedPropertiesAsync(db);
        var owner = await db.Users.SingleAsync(user => user.Id == "producer-a");
        var foreignOwner = await db.Users.SingleAsync(user => user.Id == "producer-b");

        var ownedField = new Field
        {
            Name = "Talhão A",
            Code = "A-1",
            CropType = "Soja",
            AreaHectares = 12,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty
        };
        var foreignField = new Field
        {
            Name = "Talhão B",
            Code = "B-1",
            CropType = "Milho",
            AreaHectares = 8,
            PropertyId = foreignProperty.Id,
            Property = foreignProperty
        };
        var ownedProduct = new AgriculturalProduct
        {
            Name = "Produto A",
            Category = ProductCategory.Seeds,
            UnitOfMeasure = "kg",
            OwnerUserId = owner.Id,
            OwnerUser = owner
        };
        var foreignProduct = new AgriculturalProduct
        {
            Name = "Produto B",
            Category = ProductCategory.Seeds,
            UnitOfMeasure = "kg",
            OwnerUserId = foreignOwner.Id,
            OwnerUser = foreignOwner
        };
        var ownedLot = new StockLot
        {
            LotNumber = "LOTE-A",
            AvailableQuantity = 10,
            MinimumQuantity = 1,
            OwnerUserId = owner.Id,
            PropertyId = ownedProperty.Id,
            Product = ownedProduct,
            Property = ownedProperty
        };
        var foreignLot = new StockLot
        {
            LotNumber = "LOTE-B",
            AvailableQuantity = 10,
            MinimumQuantity = 1,
            OwnerUserId = foreignOwner.Id,
            PropertyId = foreignProperty.Id,
            Product = foreignProduct,
            Property = foreignProperty
        };

        db.AddRange(ownedField, foreignField, ownedProduct, foreignProduct, ownedLot, foreignLot);
        await db.SaveChangesAsync();

        var ownedOperation = CreateReportOperation(
            owner.Id, ownedProperty, ownedField, ownedProduct, ownedLot, "=HYPERLINK(\"https://example.invalid\")");
        var foreignOperation = CreateReportOperation(
            foreignOwner.Id, foreignProperty, foreignField, foreignProduct, foreignLot, "FOREIGN-LEAK");
        db.AgriculturalOperations.AddRange(ownedOperation, foreignOperation);
        await db.SaveChangesAsync();

        var controller = CreateReportsController(db, "producer-a");
        var result = await controller.OperationsCsv();

        var file = Assert.IsType<FileContentResult>(result);
        var csv = Encoding.UTF8.GetString(file.FileContents);
        Assert.Contains("'=HYPERLINK", csv);
        Assert.DoesNotContain("FOREIGN-LEAK", csv);
    }

    [Fact]
    public async Task FieldEdit_RejectsPropertyChangeAfterAgriculturalOperation()
    {
        await using var db = CreateContext();
        var (ownedProperty, _) = await SeedPropertiesAsync(db);
        var secondOwnedProperty = CreateProperty("producer-a", "Fazenda A2");
        var owner = await db.Users.SingleAsync(user => user.Id == "producer-a");
        var field = new Field
        {
            Name = "Talhão A",
            Code = "A-1",
            CropType = "Soja",
            AreaHectares = 12,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty
        };
        var product = new AgriculturalProduct
        {
            Name = "Produto A",
            Category = ProductCategory.Seeds,
            UnitOfMeasure = "kg",
            OwnerUserId = owner.Id,
            OwnerUser = owner
        };
        var lot = new StockLot
        {
            LotNumber = "LOTE-A",
            AvailableQuantity = 10,
            MinimumQuantity = 1,
            OwnerUserId = owner.Id,
            PropertyId = ownedProperty.Id,
            Product = product,
            Property = ownedProperty
        };
        db.Properties.Add(secondOwnedProperty);
        db.AddRange(field, product, lot);
        await db.SaveChangesAsync();

        var operation = CreateReportOperation(
            owner.Id, ownedProperty, field, product, lot, "Operador");
        db.AgriculturalOperations.Add(operation);
        await db.SaveChangesAsync();

        var controller = CreateFieldsController(db, owner.Id);
        var result = await controller.Edit(field.Id, new FieldEditViewModel
        {
            Id = field.Id,
            PropertyId = secondOwnedProperty.Id,
            Name = field.Name,
            Code = field.Code,
            CropType = field.CropType,
            AreaHectares = field.AreaHectares
        });

        Assert.IsType<ViewResult>(result);
        Assert.Contains(controller.ModelState, item =>
            item.Key == nameof(FieldEditViewModel.PropertyId));
        Assert.Equal(ownedProperty.Id, field.PropertyId);
    }

    [Fact]
    public async Task PropertyDetails_HidesAnotherProducersProperty()
    {
        await using var db = CreateContext();
        var (owned, foreign) = await SeedPropertiesAsync(db);
        var controller = CreatePropertiesController(db, "producer-a");

        var result = await controller.Details(foreign.Id);

        Assert.IsType<NotFoundResult>(result);
        Assert.NotEqual(owned.Id, foreign.Id);
    }

    [Fact]
    public async Task PropertyCreate_AssignsOwnerFromAuthenticatedPrincipal()
    {
        await using var db = CreateContext();
        await SeedUsersAsync(db);
        var controller = CreatePropertiesController(db, "producer-a");

        var result = await controller.Create(new PropertyCreateViewModel
        {
            Name = "Fazenda Nova",
            OwnerName = "Produtor A",
            City = "Campo Verde",
            State = "MT",
            Country = "Brasil",
            TotalAreaHectares = 125
        });

        Assert.IsType<RedirectToActionResult>(result);
        var created = await db.Properties.SingleAsync(item => item.Name == "Fazenda Nova");
        Assert.Equal("producer-a", created.OwnerUserId);
    }

    [Fact]
    public async Task TractorEdit_UpdatesOnlyOwnedEquipment()
    {
        await using var db = CreateContext();
        var (owned, _) = await SeedPropertiesAsync(db);
        var tractor = CreateTractor(owned.Id);
        db.Tractors.Add(tractor);
        await db.SaveChangesAsync();
        var controller = CreateTractorsController(db, "producer-a");

        var result = await controller.Edit(tractor.Id, new TractorEditViewModel
        {
            Id = tractor.Id,
            PropertyId = owned.Id,
            Name = "Trator atualizado",
            ManufacturingYear = DateTime.UtcNow.Year - 1,
            CurrentHourMeter = 125,
            Status = EquipmentStatus.Active
        });

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Trator atualizado", (await db.Tractors.SingleAsync()).Name);
    }

    [Fact]
    public async Task FieldDetails_HidesFieldFromAnotherProducer()
    {
        await using var db = CreateContext();
        var (_, foreign) = await SeedPropertiesAsync(db);
        var field = new Field
        {
            Name = "Talhão 1",
            Code = "T-1",
            AreaHectares = 12,
            CropType = "Milho",
            CreatedAt = DateTimeOffset.UtcNow,
            PropertyId = foreign.Id
        };
        db.Fields.Add(field);
        await db.SaveChangesAsync();
        var controller = CreateFieldsController(db, "producer-a");

        var result = await controller.Details(field.Id);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task FieldCreate_RejectsPropertyOwnedByAnotherProducer()
    {
        await using var db = CreateContext();
        var (_, foreign) = await SeedPropertiesAsync(db);
        var controller = CreateFieldsController(db, "producer-a");

        var result = await controller.Create(new FieldCreateViewModel
        {
            PropertyId = foreign.Id,
            Name = "Talhão indevido",
            Code = "T-2",
            AreaHectares = 10,
            CropType = "Soja"
        });

        Assert.IsType<ViewResult>(result);
        Assert.Contains(controller.ModelState, item => item.Key == nameof(FieldCreateViewModel.PropertyId));
        Assert.Empty(await db.Fields.ToListAsync());
    }

    [Fact]
    public async Task TractorDetails_HidesEquipmentFromAnotherProducer()
    {
        await using var db = CreateContext();
        var (_, foreign) = await SeedPropertiesAsync(db);
        var tractor = CreateTractor(foreign.Id);
        db.Tractors.Add(tractor);
        await db.SaveChangesAsync();
        var controller = CreateTractorsController(db, "producer-a");

        var result = await controller.Details(tractor.Id);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ImplementDetails_HidesEquipmentFromAnotherProducer()
    {
        await using var db = CreateContext();
        var (_, foreign) = await SeedPropertiesAsync(db);
        var implement = CreateImplement(foreign.Id);
        db.Implements.Add(implement);
        await db.SaveChangesAsync();
        var controller = CreateImplementsController(db, "producer-a");

        var result = await controller.Details(implement.Id);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task AssignmentCreate_RejectsEquipmentFromDifferentProperties()
    {
        await using var db = CreateContext();
        var (owned, _) = await SeedPropertiesAsync(db);
        var secondOwnedProperty = CreateProperty("producer-a", "Fazenda B");
        db.Properties.Add(secondOwnedProperty);
        await db.SaveChangesAsync();
        var tractor = CreateTractor(owned.Id);
        var implement = CreateImplement(secondOwnedProperty.Id);
        db.AddRange(tractor, implement);
        await db.SaveChangesAsync();
        var controller = CreateAssignmentsController(db, "producer-a");

        var result = await controller.Create(new EquipmentAssignmentCreateViewModel
        {
            TractorId = tractor.Id,
            ImplementId = implement.Id
        });

        Assert.IsType<ViewResult>(result);
        Assert.Contains(controller.ModelState.Values,
            value => value.Errors.Any(error => error.ErrorMessage.Contains("mesma propriedade")));
        Assert.Empty(await db.TractorImplementAssignments.ToListAsync());
    }

    [Fact]
    public async Task AssignmentCreate_RejectsSecondActiveAssociation()
    {
        await using var db = CreateContext();
        var (owned, _) = await SeedPropertiesAsync(db);
        var tractor = CreateTractor(owned.Id);
        var implement = CreateImplement(owned.Id);
        db.AddRange(tractor, implement);
        await db.SaveChangesAsync();
        db.TractorImplementAssignments.Add(new TractorImplementAssignment
        {
            PropertyId = owned.Id,
            TractorId = tractor.Id,
            ImplementId = implement.Id,
            StartedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        var controller = CreateAssignmentsController(db, "producer-a");
        var input = new EquipmentAssignmentCreateViewModel
        {
            TractorId = tractor.Id,
            ImplementId = implement.Id
        };

        var result = await controller.Create(input);

        Assert.IsType<ViewResult>(result);
        Assert.Single(await db.TractorImplementAssignments.Where(item => item.EndedAt == null).ToListAsync());
    }

    [Fact]
    public async Task MaintenanceCreate_RejectsHourMeterForImplement()
    {
        await using var db = CreateContext();
        var (owned, _) = await SeedPropertiesAsync(db);
        var implement = CreateImplement(owned.Id);
        db.Implements.Add(implement);
        await db.SaveChangesAsync();
        var controller = CreateMaintenancesController(db, "producer-a");
        var input = new EquipmentMaintenanceCreateViewModel
        {
            PropertyId = owned.Id,
            SelectedEquipment = $"{(int)EquipmentKind.Implement}:{implement.Id}",
            MaintenanceType = EquipmentMaintenanceType.Preventive,
            MaintainedOn = DateOnly.FromDateTime(DateTime.Today),
            Description = "Troca de componentes",
            HourMeter = 10
        };

        var result = await controller.Create(input);

        Assert.IsType<ViewResult>(result);
        Assert.Contains(controller.ModelState, item => item.Key == nameof(input.HourMeter));
        Assert.Empty(await db.EquipmentMaintenances.ToListAsync());
    }

    [Fact]
    public async Task MaintenanceCreate_StoresValidImplementMaintenance()
    {
        await using var db = CreateContext();
        var (owned, _) = await SeedPropertiesAsync(db);
        var implement = CreateImplement(owned.Id);
        db.Implements.Add(implement);
        await db.SaveChangesAsync();
        var controller = CreateMaintenancesController(db, "producer-a");

        var result = await controller.Create(new EquipmentMaintenanceCreateViewModel
        {
            PropertyId = owned.Id,
            SelectedEquipment = $"{(int)EquipmentKind.Implement}:{implement.Id}",
            MaintenanceType = EquipmentMaintenanceType.Preventive,
            MaintainedOn = DateOnly.FromDateTime(DateTime.Today),
            Description = "Troca de componentes"
        });

        Assert.IsType<RedirectToActionResult>(result);
        var saved = await db.EquipmentMaintenances.SingleAsync();
        Assert.Equal(owned.Id, saved.PropertyId);
        Assert.Equal(implement.Id, saved.ImplementId);
        Assert.Null(saved.TractorId);
    }

    [Fact]
    public async Task MaintenanceDetails_HidesRecordFromAnotherProducer()
    {
        await using var db = CreateContext();
        var (_, foreign) = await SeedPropertiesAsync(db);
        var tractor = CreateTractor(foreign.Id);
        db.Tractors.Add(tractor);
        await db.SaveChangesAsync();
        var maintenance = new EquipmentMaintenance
        {
            PropertyId = foreign.Id,
            TractorId = tractor.Id,
            MaintenanceType = EquipmentMaintenanceType.Corrective,
            MaintainedOn = DateOnly.FromDateTime(DateTime.Today),
            Description = "Reparo",
        };
        db.EquipmentMaintenances.Add(maintenance);
        await db.SaveChangesAsync();
        var controller = CreateMaintenancesController(db, "producer-a");

        var result = await controller.Details(maintenance.Id);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void FieldValidation_RejectsUnclosedGeoJsonPolygon()
    {
        var model = new FieldCreateViewModel
        {
            PropertyId = 1,
            Name = "Talhão",
            Code = "T-3",
            AreaHectares = 5,
            CropType = "Soja",
            BoundaryCoordinates = """
                {"type":"Polygon","coordinates":[[[0,0],[1,0],[1,1],[0,1]]]}
                """
        };
        var errors = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            model,
            new ValidationContext(model),
            errors,
            validateAllProperties: true);

        Assert.False(isValid);
        Assert.Contains(errors, error => error.ErrorMessage!.Contains("fechar o polígono"));
    }

    [Fact]
    public void GeoJsonAreaCalculator_SubtractsHolesAndRejectsInvalidGeometry()
    {
        const string polygon = """
            {"type":"Polygon","coordinates":[
              [[0,0],[1,0],[1,1],[0,1],[0,0]],
              [[0.25,0.25],[0.75,0.25],[0.75,0.75],[0.25,0.75],[0.25,0.25]]
            ]}
            """;

        var areaWithHole = GeoJsonAreaCalculator.CalculateHectares(polygon);
        var areaWithoutGeometry = GeoJsonAreaCalculator.CalculateHectares(
            """{"type":"Polygon","coordinates":[[[0,0],[1,0],[1,1],[0,1]]]}""");

        Assert.NotNull(areaWithHole);
        Assert.InRange((double)areaWithHole!.Value, 900_000, 940_000);
        Assert.Null(areaWithoutGeometry);
    }

    [Fact]
    public void StockQuantityRules_PreventsNegativeBalanceAndAppliesSignedAdjustment()
    {
        Assert.False(StockQuantityRules.TryApplyDelta(2m, -3m, out _));
        Assert.True(StockQuantityRules.TryCalculateDelta(
            StockMovementType.Adjustment,
            -1.5m,
            out var adjustment));
        Assert.Equal(-1.5m, adjustment);
        Assert.True(StockQuantityRules.TryApplyDelta(4m, adjustment, out var updatedBalance));
        Assert.Equal(2.5m, updatedBalance);
    }

    [Fact]
    public async Task ConfirmOperation_DeductsOnceAndRemainsOwnerScoped()
    {
        var db = CreateContext(ignoreTransactions: true);
        var (ownedProperty, _) = await SeedPropertiesAsync(db);
        var owner = await db.Users.SingleAsync(user => user.Id == "producer-a");
        var field = new Field
        {
            Name = "Talhão 1",
            Code = "T-1",
            CropType = "Soja",
            AreaHectares = 12,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty
        };
        var product = new AgriculturalProduct
        {
            Name = "Semente",
            Category = ProductCategory.Seeds,
            UnitOfMeasure = "kg",
            OwnerUserId = owner.Id,
            OwnerUser = owner
        };
        var lot = new StockLot
        {
            LotNumber = "LOTE-1",
            AvailableQuantity = 20,
            MinimumQuantity = 1,
            OwnerUserId = owner.Id,
            PropertyId = ownedProperty.Id,
            Property = ownedProperty,
            Product = product
        };
        var operation = new AgriculturalOperation
        {
            Status = AgriculturalOperationStatus.Draft,
            OperationDate = DateOnly.FromDateTime(DateTime.Today),
            OperatorName = "Operador",
            QuantityUsed = 5,
            AreaTreatedHectares = 2,
            CreatedAt = DateTimeOffset.UtcNow,
            OwnerUserId = owner.Id,
            Property = ownedProperty,
            Field = field,
            Product = product,
            StockLot = lot
        };

        db.Fields.Add(field);
        db.AgriculturalProducts.Add(product);
        db.StockLots.Add(lot);
        await db.SaveChangesAsync();
        operation.PropertyId = ownedProperty.Id;
        operation.FieldId = field.Id;
        operation.ProductId = product.Id;
        operation.StockLotId = lot.Id;
        db.AgriculturalOperations.Add(operation);
        await db.SaveChangesAsync();

        var service = new AgriculturalOperationService(db);
        var firstResult = await service.ConfirmAsync(owner.Id, operation.Id);
        var secondResult = await service.ConfirmAsync(owner.Id, operation.Id);
        var foreignResult = await service.ConfirmAsync("producer-b", operation.Id);

        Assert.Equal(OperationConfirmationStatus.Confirmed, firstResult);
        Assert.Equal(OperationConfirmationStatus.AlreadyConfirmed, secondResult);
        Assert.Equal(OperationConfirmationStatus.NotFound, foreignResult);
        Assert.Equal(15m, (await db.StockLots.SingleAsync(item => item.Id == lot.Id)).AvailableQuantity);
        Assert.Single(await db.StockMovements.ToListAsync());
    }

    [Fact]
    public void PropertyValidation_ParsesDecimalLimitsUnderPortugueseCulture()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
            var model = new PropertyCreateViewModel
            {
                Name = "Fazenda",
                OwnerName = "Produtor",
                City = "Cidade",
                State = "UF",
                Country = "Brasil",
                TotalAreaHectares = 0.5m
            };
            var errors = new List<ValidationResult>();

            var isValid = Validator.TryValidateObject(
                model,
                new ValidationContext(model),
                errors,
                validateAllProperties: true);

            Assert.True(isValid, string.Join("; ", errors.Select(error => error.ErrorMessage)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static ApplicationDbContext CreateContext(bool ignoreTransactions = false)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"));
        if (ignoreTransactions)
        {
            optionsBuilder.ConfigureWarnings(warnings =>
                warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning));
        }

        return new ApplicationDbContext(optionsBuilder.Options);
    }

    private static async Task SeedUsersAsync(ApplicationDbContext db)
    {
        db.Users.AddRange(
            new ApplicationUser { Id = "producer-a", UserName = "producer-a" },
            new ApplicationUser { Id = "producer-b", UserName = "producer-b" });
        await db.SaveChangesAsync();
    }

    private static async Task<(Property Owned, Property Foreign)> SeedPropertiesAsync(
        ApplicationDbContext db)
    {
        await SeedUsersAsync(db);
        var owned = CreateProperty("producer-a", "Fazenda A");
        var foreign = CreateProperty("producer-b", "Fazenda B");
        db.Properties.AddRange(owned, foreign);
        await db.SaveChangesAsync();
        return (owned, foreign);
    }

    private static Property CreateProperty(string ownerUserId, string name) => new()
    {
        Name = name,
        OwnerName = ownerUserId,
        City = "Cidade",
        State = "UF",
        Country = "Brasil",
        TotalAreaHectares = 100,
        CreatedAt = DateTimeOffset.UtcNow,
        OwnerUserId = ownerUserId
    };

    private static Tractor CreateTractor(int propertyId) => new()
    {
        Name = "Trator teste",
        ManufacturingYear = DateTime.UtcNow.Year,
        PropertyId = propertyId,
        CurrentHourMeter = 100,
        CreatedAt = DateTimeOffset.UtcNow
    };

    private static AgriculturalOperation CreateReportOperation(
        string ownerUserId,
        Property property,
        Field field,
        AgriculturalProduct product,
        StockLot lot,
        string operatorName) => new()
    {
        Status = AgriculturalOperationStatus.Draft,
        OperationDate = DateOnly.FromDateTime(DateTime.Today),
        OperatorName = operatorName,
        QuantityUsed = 2,
        AreaTreatedHectares = 1,
        CreatedAt = DateTimeOffset.UtcNow,
        OwnerUserId = ownerUserId,
        PropertyId = property.Id,
        FieldId = field.Id,
        ProductId = product.Id,
        StockLotId = lot.Id,
        Property = property,
        Field = field,
        Product = product,
        StockLot = lot
    };

    private static Implement CreateImplement(int propertyId) => new()
    {
        Name = "Implemento teste",
        Category = "Grade",
        PropertyId = propertyId,
        CreatedAt = DateTimeOffset.UtcNow
    };

    private static PropertiesController CreatePropertiesController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new PropertiesController(
            db,
            CreateUserManager(),
            new NoDependentsChecker(),
            NullLogger<PropertiesController>.Instance);
        SetPrincipal(controller, userId);
        return controller;
    }

    private static ReportsController CreateReportsController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new ReportsController(db, CreateUserManager());
        SetPrincipal(controller, userId);
        return controller;
    }

    private static FieldsController CreateFieldsController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new FieldsController(
            db,
            CreateUserManager(),
            new NoDependentsChecker(),
            NullLogger<FieldsController>.Instance);
        SetPrincipal(controller, userId);
        return controller;
    }

    private static TractorsController CreateTractorsController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new TractorsController(
            db,
            CreateUserManager(),
            NullLogger<TractorsController>.Instance);
        SetPrincipal(controller, userId);
        return controller;
    }

    private static ImplementsController CreateImplementsController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new ImplementsController(
            db,
            CreateUserManager(),
            NullLogger<ImplementsController>.Instance);
        SetPrincipal(controller, userId);
        return controller;
    }

    private static EquipmentAssignmentsController CreateAssignmentsController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new EquipmentAssignmentsController(db, CreateUserManager());
        SetPrincipal(controller, userId);
        return controller;
    }

    private static EquipmentMaintenancesController CreateMaintenancesController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new EquipmentMaintenancesController(db, CreateUserManager());
        SetPrincipal(controller, userId);
        return controller;
    }

    private static FieldAlertsController CreateFieldAlertsController(
        ApplicationDbContext db,
        string userId)
    {
        var controller = new FieldAlertsController(
            db,
            CreateUserManager(),
            NullLogger<FieldAlertsController>.Instance);
        SetPrincipal(controller, userId);
        controller.TempData = new TempDataDictionary(
            controller.ControllerContext.HttpContext,
            new TestTempDataProvider());
        return controller;
    }

    private static TestUserManager CreateUserManager() => new();

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }

    private static void AssertRateLimitPolicy(string actionName, string expectedPolicy)
    {
        var action = typeof(AuthController)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Single(method => method.Name == actionName
                && method.GetCustomAttribute<HttpPostAttribute>() is not null);
        var attribute = action.GetCustomAttribute<EnableRateLimitingAttribute>();
        Assert.Equal(expectedPolicy, attribute?.PolicyName);
    }

    private static void SetPrincipal(Controller controller, string userId)
    {
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, userId)],
                    authenticationType: "UnitTest"))
            }
        };
    }

    private sealed class NoDependentsChecker : IRelationshipDependencyChecker
    {
        public Task<bool> HasDependentsAsync<TEntity>(int entityId)
            where TEntity : class => Task.FromResult(false);
    }

    private sealed class TestUserManager : UserManager<ApplicationUser>
    {
        public TestUserManager()
            : base(
                new EmptyUserStore(),
                Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
                new PasswordHasher<ApplicationUser>(),
                [],
                [],
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                new ServiceCollection().BuildServiceProvider(),
                NullLogger<UserManager<ApplicationUser>>.Instance)
        {
        }
    }

    private sealed class EmptyUserStore : IUserStore<ApplicationUser>
    {
        public void Dispose()
        {
        }

        public Task<string> GetUserIdAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) =>
            Task.FromResult(user.Id);

        public Task<string?> GetUserNameAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) =>
            Task.FromResult(user.UserName);

        public Task SetUserNameAsync(
            ApplicationUser user,
            string? userName,
            CancellationToken cancellationToken)
        {
            user.UserName = userName;
            return Task.CompletedTask;
        }

        public Task<string?> GetNormalizedUserNameAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) =>
            Task.FromResult(user.NormalizedUserName);

        public Task SetNormalizedUserNameAsync(
            ApplicationUser user,
            string? normalizedName,
            CancellationToken cancellationToken)
        {
            user.NormalizedUserName = normalizedName;
            return Task.CompletedTask;
        }

        public Task<IdentityResult> CreateAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> UpdateAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> DeleteAsync(
            ApplicationUser user,
            CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<ApplicationUser?> FindByIdAsync(
            string userId,
            CancellationToken cancellationToken) =>
            Task.FromResult<ApplicationUser?>(null);

        public Task<ApplicationUser?> FindByNameAsync(
            string normalizedUserName,
            CancellationToken cancellationToken) =>
            Task.FromResult<ApplicationUser?>(null);
    }
}
