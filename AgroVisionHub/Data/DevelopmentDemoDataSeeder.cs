using System.Text.Json;
using AgroVisionHub.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Data;

internal static class DevelopmentDemoDataSeeder
{
    private static readonly PropertySeed[] PropertySeeds =
    [
        new("Fazenda Santa Clara", "João Carlos Almeida", "Jaú", "SP", "Brasil", 850m, -22.2965m, -48.5584m),
        new("Fazenda Boa Vista", "Maria Helena Souza", "Barra Bonita", "SP", "Brasil", 420m, -22.4947m, -48.5581m)
    ];

    private static readonly FieldSeed[] FieldSeeds =
    [
        new("Fazenda Santa Clara", "Talhão Norte", "T-01", "Soja", "Argiloso", 160m,
            new DateOnly(2026, 10, 18), new DateOnly(2027, 2, 20), -22.2805m, -48.564m,
            "Soja safra 2026/2027, plantio em outubro."),
        new("Fazenda Santa Clara", "Talhão Sul", "T-02", "Cana-de-açúcar", "Argiloso", 240m,
            new DateOnly(2026, 3, 10), new DateOnly(2027, 6, 15), -22.3105m, -48.556m,
            "Cana planta de 18 meses, colheita prevista para o meio de 2027."),
        new("Fazenda Santa Clara", "Talhão Leste", "T-03", "Amendoim", "Arenoso", 110m,
            new DateOnly(2026, 11, 5), new DateOnly(2027, 3, 25), -22.295m, -48.538m,
            "Amendoim em rotação com cana."),
        new("Fazenda Santa Clara", "Talhão Oeste", "T-04", "Soja", "Misto", 135m,
            new DateOnly(2026, 10, 25), new DateOnly(2027, 2, 28), -22.297m, -48.579m,
            "Área com histórico de compactação, em acompanhamento."),
        new("Fazenda Santa Clara", "Talhão Várzea", "T-05", "Cana-de-açúcar", "Argiloso", 150m,
            new DateOnly(2025, 9, 20), new DateOnly(2027, 5, 10), -22.32m, -48.572m,
            "Cana soca, segundo corte."),
        new("Fazenda Boa Vista", "Talhão Café Alto", "B-01", "Café", "Argiloso", 130m,
            new DateOnly(2022, 11, 12), new DateOnly(2027, 6, 20), -22.485m, -48.565m,
            "Lavoura adulta, variedade Catuaí."),
        new("Fazenda Boa Vista", "Talhão Citros", "B-02", "Citros", "Misto", 110m,
            new DateOnly(2021, 10, 5), new DateOnly(2027, 7, 30), -22.504m, -48.548m,
            "Laranja pera, pomar em produção."),
        new("Fazenda Boa Vista", "Talhão Soja Baixada", "B-03", "Soja", "Arenoso", 90m,
            new DateOnly(2026, 11, 2), new DateOnly(2027, 3, 5), -22.498m, -48.57m,
            "Soja em área de baixada.")
    ];

    private static readonly TractorSeed[] TractorSeeds =
    [
        new("Fazenda Santa Clara", "Trator 01", "John Deere", "6110J", 2021, "JD-6110J-0421",
            2840.5m, EquipmentStatus.Active, "Uso em plantio e tratos culturais."),
        new("Fazenda Santa Clara", "Trator 02", "New Holland", "T7.240", 2019, "NH-T7-1907",
            5120m, EquipmentStatus.UnderMaintenance, "Aguardando troca do sistema hidráulico."),
        new("Fazenda Boa Vista", "Trator 03", "Massey Ferguson", "4707", 2022, "MF-4707-2209",
            1630.2m, EquipmentStatus.Active, null)
    ];

    private static readonly ImplementSeed[] ImplementSeeds =
    [
        new("Fazenda Santa Clara", "Pulverizador 01", "Pulverizador", "Jacto", "Uniport 3030",
            "JC-3030-118", EquipmentStatus.Active, "Barra de 30 m."),
        new("Fazenda Santa Clara", "Plantadeira 01", "Plantadeira", "Jumil", "Exacta Air",
            "JM-EA-0723", EquipmentStatus.Active, null),
        new("Fazenda Santa Clara", "Grade 01", "Grade", "Baldan", "GPAC",
            "BD-GP-3341", EquipmentStatus.UnderMaintenance, "Troca de discos."),
        new("Fazenda Boa Vista", "Pulverizador 02", "Pulverizador", "Montana", "Parruda 2000",
            "MT-PR-5502", EquipmentStatus.Active, "Uso em café e citros.")
    ];

    private static readonly DroneSeed[] DroneSeeds =
    [
        new("Fazenda Santa Clara", "Drone 01", "DJI", "Agras T40", "DJI-T40-001",
            EquipmentStatus.Active, "Equipamento cadastrado para organização das vistorias."),
        new("Fazenda Santa Clara", "Drone 02", "DJI", "Mavic 3 Multispectral", "DJI-M3M-014",
            EquipmentStatus.Active, null),
        new("Fazenda Boa Vista", "Drone 03", "DJI", "Mavic 3 Enterprise", "DJI-M3E-027",
            EquipmentStatus.UnderMaintenance, "Troca de hélices e calibração de gimbal.")
    ];

    private static readonly ProductSeed[] ProductSeeds =
    [
        new("Glifosato 480 SL", "AgroQuim", ProductCategory.CropProtection, "L",
            "Glifosato", "Herbicida de manejo pré-plantio."),
        new("Fungicida Triazol + Estrobilurina", "AgroQuim", ProductCategory.CropProtection, "L",
            "Azoxistrobina + Ciproconazol", "Controle de doenças foliares em soja e amendoim."),
        new("Ureia 45% N", "NutriSolo", ProductCategory.Fertilizer, "kg",
            null, "Adubação nitrogenada de cobertura."),
        new("Cloreto de Potássio (KCl)", "NutriSolo", ProductCategory.Fertilizer, "kg",
            null, "Fonte de potássio."),
        new("Semente de Soja", "SementesVale", ProductCategory.Seeds, "saco",
            null, "Cultivar para a região Centro-Oeste Paulista."),
        new("Óleo Diesel S10", "Distribuidora Local", ProductCategory.Other, "L",
            null, "Combustível para abastecimento de máquinas.")
    ];

    private static readonly StockLotSeed[] StockLotSeeds =
    [
        new("Fazenda Santa Clara", "Glifosato 480 SL", "GLI-2026-031", 1200m, 400m,
            new DateOnly(2028, 3, 15), "Galpão 1, prateleira A"),
        new("Fazenda Santa Clara", "Fungicida Triazol + Estrobilurina", "FUN-2026-012", 180m, 300m,
            new DateOnly(2027, 6, 30), "Galpão 1, prateleira B"),
        new("Fazenda Santa Clara", "Ureia 45% N", "URE-2026-077", 20000m, 5000m,
            new DateOnly(2027, 12, 31), "Armazém de fertilizantes"),
        new("Fazenda Santa Clara", "Semente de Soja", "SOJ-2026-005", 260m, 50m,
            new DateOnly(2026, 12, 28), "Galpão 2"),
        new("Fazenda Santa Clara", "Óleo Diesel S10", "DSL-2026-112", 8000m, 3000m,
            null, "Tanque de combustível"),
        new("Fazenda Boa Vista", "Cloreto de Potássio (KCl)", "KCL-2026-019", 4000m, 6000m,
            new DateOnly(2028, 1, 31), "Armazém central"),
        new("Fazenda Boa Vista", "Glifosato 480 SL", "GLI-2026-044", 600m, 200m,
            new DateOnly(2028, 5, 20), "Galpão principal"),
        new("Fazenda Boa Vista", "Óleo Diesel S10", "DSL-2026-118", 2500m, 1000m,
            null, "Tanque de combustível")
    ];

    private static readonly MaintenanceSeed[] MaintenanceSeeds =
    [
        new("Fazenda Santa Clara", "Trator 01", EquipmentMaintenanceType.Preventive,
            new DateOnly(2026, 10, 2), "Troca de óleo do motor, filtros de ar e combustível.",
            1850m, 2800m),
        new("Fazenda Santa Clara", "Trator 02", EquipmentMaintenanceType.Corrective,
            new DateOnly(2026, 11, 24), "Vazamento no sistema hidráulico; troca de mangueiras e vedações.",
            6400m, 5120m),
        new("Fazenda Santa Clara", "Pulverizador 01", EquipmentMaintenanceType.Preventive,
            new DateOnly(2026, 10, 8), "Revisão de bicos, bomba e calibração antes da safra.",
            2200m, null),
        new("Fazenda Santa Clara", "Grade 01", EquipmentMaintenanceType.Corrective,
            new DateOnly(2026, 12, 3), "Substituição de 6 discos desgastados.",
            3100m, null),
        new("Fazenda Boa Vista", "Trator 03", EquipmentMaintenanceType.Preventive,
            new DateOnly(2026, 9, 15), "Revisão das 1.500 horas: óleo, filtros e graxeiras.",
            1450m, 1600m)
    ];

    private static readonly AlertSeed[] AlertSeeds =
    [
        new("T-04", "Percevejo na borda oeste da soja",
            "Equipe observou percevejos e folhas danificadas em cerca de 20 m da borda. Sugerida vistoria com drone.",
            FieldAlertCategory.PestObservation, FieldAlertSeverity.High, FieldAlertStatus.Assigned,
            new DateOnly(2026, 12, 6), null, "Drone 02"),
        new("T-01", "Falhas de emergência no centro do talhão",
            "Trecho com menor densidade de plantas após o plantio.",
            FieldAlertCategory.Other, FieldAlertSeverity.Medium, FieldAlertStatus.Open,
            new DateOnly(2026, 12, 5), null, null),
        new("T-02", "Fumaça observada próxima à divisa sul",
            "Fumaça avistada pela equipe de campo. Registro manual para verificação; não confirma incêndio.",
            FieldAlertCategory.Other, FieldAlertSeverity.High, FieldAlertStatus.Resolved,
            new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 3), null),
        new("B-01", "Manchas em folhas na lavoura de café",
            "Manchas em poucas plantas da fileira 12.",
            FieldAlertCategory.DiseaseObservation, FieldAlertSeverity.Low, FieldAlertStatus.Open,
            new DateOnly(2026, 12, 8), null, null)
    ];

    private static readonly OperationSeed[] OperationSeeds =
    [
        new(new DateOnly(2026, 10, 10), "T-01", "GLI-2026-031", "Glifosato 480 SL",
            360m, 160m, "Pulverizador 01", "Carlos Pereira"),
        new(new DateOnly(2026, 10, 17), "T-04", "GLI-2026-031", "Glifosato 480 SL",
            290m, 135m, "Pulverizador 01", "Carlos Pereira"),
        new(new DateOnly(2026, 11, 20), "T-02", "URE-2026-077", "Ureia 45% N",
            12000m, 240m, "Trator 01", "Rafael Gomes"),
        new(new DateOnly(2026, 11, 28), "T-05", "URE-2026-077", "Ureia 45% N",
            7500m, 150m, "Trator 01", "Rafael Gomes"),
        new(new DateOnly(2026, 12, 1), "B-03", "GLI-2026-044", "Glifosato 480 SL",
            190m, 90m, "Pulverizador 02", "Marcos Lima"),
        new(new DateOnly(2026, 12, 4), "B-01", "KCL-2026-019", "Cloreto de Potássio (KCl)",
            5200m, 130m, "Trator 03", "Marcos Lima"),
        new(new DateOnly(2026, 12, 7), "T-01", "FUN-2026-012", "Fungicida Triazol + Estrobilurina",
            120m, 160m, "Pulverizador 01", "Carlos Pereira")
    ];

    public static async Task SeedAsync(ApplicationDbContext dbContext, string ownerUserId)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        if (await HasDemoDatasetAsync(dbContext, ownerUserId))
        {
            await transaction.CommitAsync();
            return;
        }

        var propertyIds = await dbContext.Properties
            .Where(property => property.OwnerUserId == ownerUserId)
            .Select(property => property.Id)
            .ToListAsync();

        await dbContext.StockMovements
            .Where(movement => movement.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();
        await dbContext.DroneAlertAssignments
            .Where(assignment => assignment.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();
        await dbContext.AgriculturalOperations
            .Where(operation => operation.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();
        await dbContext.FieldAlerts
            .Where(alert => alert.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();
        await dbContext.EquipmentMaintenances
            .Where(maintenance => propertyIds.Contains(maintenance.PropertyId))
            .ExecuteDeleteAsync();
        await dbContext.StockLots
            .Where(lot => lot.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();
        await dbContext.TractorImplementAssignments
            .Where(assignment => propertyIds.Contains(assignment.PropertyId))
            .ExecuteDeleteAsync();
        await dbContext.Drones
            .Where(drone => drone.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();
        await dbContext.Tractors
            .Where(tractor => propertyIds.Contains(tractor.PropertyId))
            .ExecuteDeleteAsync();
        await dbContext.Implements
            .Where(implement => propertyIds.Contains(implement.PropertyId))
            .ExecuteDeleteAsync();
        await dbContext.Fields
            .Where(field => propertyIds.Contains(field.PropertyId))
            .ExecuteDeleteAsync();
        await dbContext.AgriculturalProducts
            .Where(product => product.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();
        await dbContext.Properties
            .Where(property => property.OwnerUserId == ownerUserId)
            .ExecuteDeleteAsync();

        var now = DateTimeOffset.UtcNow;
        var properties = PropertySeeds.ToDictionary(
            seed => seed.Name,
            seed => new Property
            {
                Name = seed.Name,
                OwnerName = seed.OwnerName,
                City = seed.City,
                State = seed.State,
                Country = seed.Country,
                TotalAreaHectares = seed.AreaHectares,
                Latitude = seed.Latitude,
                Longitude = seed.Longitude,
                CreatedAt = now,
                OwnerUserId = ownerUserId
            },
            StringComparer.Ordinal);
        dbContext.Properties.AddRange(properties.Values);
        await dbContext.SaveChangesAsync();

        var fields = FieldSeeds.ToDictionary(
            seed => seed.Code,
            seed => new Field
            {
                Name = seed.Name,
                Code = seed.Code,
                Description = seed.Description,
                AreaHectares = seed.AreaHectares,
                CropType = seed.CropType,
                SoilType = seed.SoilType,
                PlantingDate = seed.PlantingDate,
                ExpectedHarvestDate = seed.ExpectedHarvestDate,
                Latitude = seed.Latitude,
                Longitude = seed.Longitude,
                BoundaryCoordinates = CreateBoundary(seed),
                CreatedAt = now,
                PropertyId = properties[seed.PropertyName].Id
            },
            StringComparer.Ordinal);
        dbContext.Fields.AddRange(fields.Values);

        var tractors = TractorSeeds.ToDictionary(
            seed => seed.Name,
            seed => new Tractor
            {
                Name = seed.Name,
                Manufacturer = seed.Manufacturer,
                Model = seed.Model,
                ManufacturingYear = seed.ManufacturingYear,
                SerialNumber = seed.SerialNumber,
                PropertyId = properties[seed.PropertyName].Id,
                CurrentHourMeter = seed.CurrentHourMeter,
                Status = seed.Status,
                Notes = seed.Notes,
                CreatedAt = now
            },
            StringComparer.Ordinal);
        dbContext.Tractors.AddRange(tractors.Values);

        var implements = ImplementSeeds.ToDictionary(
            seed => seed.Name,
            seed => new Implement
            {
                Name = seed.Name,
                Category = seed.Category,
                Manufacturer = seed.Manufacturer,
                Model = seed.Model,
                SerialNumber = seed.SerialNumber,
                PropertyId = properties[seed.PropertyName].Id,
                Status = seed.Status,
                Notes = seed.Notes,
                CreatedAt = now
            },
            StringComparer.Ordinal);
        dbContext.Implements.AddRange(implements.Values);

        var drones = DroneSeeds.ToDictionary(
            seed => seed.Name,
            seed => new Drone
            {
                Name = seed.Name,
                Manufacturer = seed.Manufacturer,
                Model = seed.Model,
                SerialNumber = seed.SerialNumber,
                Notes = seed.Notes,
                Status = seed.Status,
                CreatedAt = now,
                PropertyId = properties[seed.PropertyName].Id,
                OwnerUserId = ownerUserId
            },
            StringComparer.Ordinal);
        dbContext.Drones.AddRange(drones.Values);

        var products = ProductSeeds.ToDictionary(
            seed => seed.Name,
            seed => new AgriculturalProduct
            {
                Name = seed.Name,
                Manufacturer = seed.Manufacturer,
                Category = seed.Category,
                UnitOfMeasure = seed.UnitOfMeasure,
                ActiveIngredient = seed.ActiveIngredient,
                Description = seed.Description,
                CreatedAt = now,
                OwnerUserId = ownerUserId
            },
            StringComparer.Ordinal);
        dbContext.AgriculturalProducts.AddRange(products.Values);
        await dbContext.SaveChangesAsync();

        var usedQuantityByLot = OperationSeeds
            .GroupBy(operation => operation.LotNumber, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(operation => operation.QuantityUsed),
                StringComparer.Ordinal);
        var entryDate = new DateOnly(2026, 9, 1);
        var lots = StockLotSeeds.ToDictionary(
            seed => seed.LotNumber,
            seed => new StockLot
            {
                LotNumber = seed.LotNumber,
                AvailableQuantity = seed.CurrentBalance
                    + usedQuantityByLot.GetValueOrDefault(seed.LotNumber),
                MinimumQuantity = seed.MinimumQuantity,
                ExpiresOn = seed.ExpiresOn,
                StorageLocation = seed.StorageLocation,
                CreatedAt = ToTimestamp(entryDate),
                OwnerUserId = ownerUserId,
                PropertyId = properties[seed.PropertyName].Id,
                ProductId = products[seed.ProductName].Id,
                RowVersion = new byte[8]
            },
            StringComparer.Ordinal);
        dbContext.StockLots.AddRange(lots.Values);
        await dbContext.SaveChangesAsync();

        dbContext.StockMovements.AddRange(lots.Values.Select(lot => new StockMovement
        {
            OwnerUserId = ownerUserId,
            PropertyId = lot.PropertyId,
            ProductId = lot.ProductId,
            StockLotId = lot.Id,
            Type = StockMovementType.Entry,
            QuantityChange = lot.AvailableQuantity,
            BalanceAfter = lot.AvailableQuantity,
            Reason = "Saldo inicial para demonstração",
            OccurredAt = ToTimestamp(entryDate)
        }));
        await dbContext.SaveChangesAsync();

        var operations = new List<AgriculturalOperation>(OperationSeeds.Length);
        foreach (var seed in OperationSeeds)
        {
            var field = fields[seed.FieldCode];
            var lot = lots[seed.LotNumber];
            var operationDate = ToTimestamp(seed.OperationDate);
            var tractorId = tractors.TryGetValue(seed.EquipmentName, out var tractor)
                ? tractor.Id
                : (int?)null;
            var implementId = implements.TryGetValue(seed.EquipmentName, out var implement)
                ? implement.Id
                : (int?)null;
            if (tractorId.HasValue == implementId.HasValue)
            {
                throw new InvalidOperationException(
                    $"O equipamento '{seed.EquipmentName}' não foi identificado de forma única.");
            }

            operations.Add(new AgriculturalOperation
            {
                Status = AgriculturalOperationStatus.Confirmed,
                OperationDate = seed.OperationDate,
                OperatorName = seed.OperatorName,
                QuantityUsed = seed.QuantityUsed,
                AreaTreatedHectares = seed.AreaTreatedHectares,
                DosePerHectare = seed.QuantityUsed / seed.AreaTreatedHectares,
                CreatedAt = operationDate,
                ConfirmedAt = operationDate.AddHours(1),
                OwnerUserId = ownerUserId,
                PropertyId = field.PropertyId,
                FieldId = field.Id,
                ProductId = products[seed.ProductName].Id,
                StockLotId = lot.Id,
                TractorId = tractorId,
                ImplementId = implementId,
                RowVersion = new byte[8]
            });
        }
        dbContext.AgriculturalOperations.AddRange(operations);
        await dbContext.SaveChangesAsync();

        var remainingByLot = lots.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.AvailableQuantity,
            StringComparer.Ordinal);
        var movements = new List<StockMovement>(operations.Count);
        for (var index = 0; index < operations.Count; index++)
        {
            var seed = OperationSeeds[index];
            var operation = operations[index];
            var lot = lots[seed.LotNumber];
            var balance = remainingByLot[seed.LotNumber] - seed.QuantityUsed;
            if (balance < 0)
            {
                throw new InvalidOperationException(
                    $"O lote '{seed.LotNumber}' não possui saldo suficiente para a demonstração.");
            }

            remainingByLot[seed.LotNumber] = balance;
            movements.Add(new StockMovement
            {
                OwnerUserId = ownerUserId,
                PropertyId = operation.PropertyId,
                ProductId = operation.ProductId,
                StockLotId = lot.Id,
                OperationId = operation.Id,
                Type = StockMovementType.Exit,
                QuantityChange = -seed.QuantityUsed,
                BalanceAfter = balance,
                Reason = $"Aplicação agrícola no talhão {seed.FieldCode}",
                OccurredAt = operation.ConfirmedAt!.Value
            });
        }

        foreach (var seed in StockLotSeeds)
        {
            lots[seed.LotNumber].AvailableQuantity = seed.CurrentBalance;
        }
        dbContext.StockMovements.AddRange(movements);

        foreach (var seed in MaintenanceSeeds)
        {
            var property = properties[seed.PropertyName];
            var tractorId = tractors.TryGetValue(seed.EquipmentName, out var tractor)
                ? tractor.Id
                : (int?)null;
            var implementId = implements.TryGetValue(seed.EquipmentName, out var implement)
                ? implement.Id
                : (int?)null;
            if (tractorId.HasValue == implementId.HasValue)
            {
                throw new InvalidOperationException(
                    $"O equipamento '{seed.EquipmentName}' não foi identificado de forma única.");
            }

            dbContext.EquipmentMaintenances.Add(new EquipmentMaintenance
            {
                MaintenanceType = seed.MaintenanceType,
                MaintainedOn = seed.MaintainedOn,
                Description = seed.Description,
                Cost = seed.Cost,
                HourMeter = seed.HourMeter,
                PropertyId = property.Id,
                TractorId = tractorId,
                ImplementId = implementId
            });
        }

        var alerts = AlertSeeds.ToDictionary(
            seed => seed.Title,
            seed =>
            {
                var field = fields[seed.FieldCode];
                var reportedAt = ToTimestamp(seed.ReportedOn);
                return new FieldAlert
                {
                    Title = seed.Title,
                    Description = seed.Description,
                    Category = seed.Category,
                    Severity = seed.Severity,
                    Status = seed.Status,
                    ReportedAt = reportedAt,
                    ResolvedAt = seed.ResolvedOn.HasValue
                        ? ToTimestamp(seed.ResolvedOn.Value)
                        : null,
                    RowVersion = new byte[8],
                    PropertyId = field.PropertyId,
                    FieldId = field.Id,
                    OwnerUserId = ownerUserId
                };
            },
            StringComparer.Ordinal);
        dbContext.FieldAlerts.AddRange(alerts.Values);
        await dbContext.SaveChangesAsync();

        foreach (var seed in AlertSeeds.Where(seed => seed.DroneName is not null))
        {
            var alert = alerts[seed.Title];
            var drone = drones[seed.DroneName!];
            dbContext.DroneAlertAssignments.Add(new DroneAlertAssignment
            {
                FieldAlertId = alert.Id,
                DroneId = drone.Id,
                PropertyId = alert.PropertyId,
                OwnerUserId = ownerUserId,
                AssignedAt = alert.ReportedAt.AddHours(1)
            });
        }

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<bool> HasDemoDatasetAsync(
        ApplicationDbContext dbContext,
        string ownerUserId)
    {
        var propertyNames = await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .Select(property => property.Name)
            .ToListAsync();

        return propertyNames.Contains("Fazenda Santa Clara", StringComparer.Ordinal)
            && propertyNames.Contains("Fazenda Boa Vista", StringComparer.Ordinal);
    }

    private static string CreateBoundary(FieldSeed field)
    {
        var latitude = (double)field.Latitude;
        var longitude = (double)field.Longitude;
        var sideKilometers = Math.Sqrt((double)field.AreaHectares) / 10d;
        var latitudeRadius = sideKilometers / 222.64d;
        var longitudeRadius = sideKilometers
            / (222.64d * Math.Cos(latitude * Math.PI / 180d));
        var west = longitude - longitudeRadius;
        var east = longitude + longitudeRadius;
        var south = latitude - latitudeRadius;
        var north = latitude + latitudeRadius;

        return JsonSerializer.Serialize(new
        {
            type = "Polygon",
            coordinates = new[]
            {
                new[]
                {
                    new[] { west, south },
                    new[] { east, south },
                    new[] { east, north },
                    new[] { west, north },
                    new[] { west, south }
                }
            }
        });
    }

    private static DateTimeOffset ToTimestamp(DateOnly date) =>
        new(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);

    private sealed record PropertySeed(
        string Name,
        string OwnerName,
        string City,
        string State,
        string Country,
        decimal AreaHectares,
        decimal Latitude,
        decimal Longitude);

    private sealed record FieldSeed(
        string PropertyName,
        string Name,
        string Code,
        string CropType,
        string SoilType,
        decimal AreaHectares,
        DateOnly PlantingDate,
        DateOnly ExpectedHarvestDate,
        decimal Latitude,
        decimal Longitude,
        string Description);

    private sealed record TractorSeed(
        string PropertyName,
        string Name,
        string Manufacturer,
        string Model,
        int ManufacturingYear,
        string SerialNumber,
        decimal CurrentHourMeter,
        EquipmentStatus Status,
        string? Notes);

    private sealed record ImplementSeed(
        string PropertyName,
        string Name,
        string Category,
        string Manufacturer,
        string Model,
        string SerialNumber,
        EquipmentStatus Status,
        string? Notes);

    private sealed record DroneSeed(
        string PropertyName,
        string Name,
        string Manufacturer,
        string Model,
        string SerialNumber,
        EquipmentStatus Status,
        string? Notes);

    private sealed record ProductSeed(
        string Name,
        string Manufacturer,
        ProductCategory Category,
        string UnitOfMeasure,
        string? ActiveIngredient,
        string Description);

    private sealed record StockLotSeed(
        string PropertyName,
        string ProductName,
        string LotNumber,
        decimal CurrentBalance,
        decimal MinimumQuantity,
        DateOnly? ExpiresOn,
        string StorageLocation);

    private sealed record MaintenanceSeed(
        string PropertyName,
        string EquipmentName,
        EquipmentMaintenanceType MaintenanceType,
        DateOnly MaintainedOn,
        string Description,
        decimal Cost,
        decimal? HourMeter);

    private sealed record AlertSeed(
        string FieldCode,
        string Title,
        string Description,
        FieldAlertCategory Category,
        FieldAlertSeverity Severity,
        FieldAlertStatus Status,
        DateOnly ReportedOn,
        DateOnly? ResolvedOn,
        string? DroneName);

    private sealed record OperationSeed(
        DateOnly OperationDate,
        string FieldCode,
        string LotNumber,
        string ProductName,
        decimal QuantityUsed,
        decimal AreaTreatedHectares,
        string EquipmentName,
        string OperatorName);
}
