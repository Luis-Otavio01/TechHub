using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<EmailTwoFactorChallenge> EmailTwoFactorChallenges =>
        Set<EmailTwoFactorChallenge>();

    public DbSet<Property> Properties => Set<Property>();

    public DbSet<Field> Fields => Set<Field>();

    public DbSet<Tractor> Tractors => Set<Tractor>();

    public DbSet<Implement> Implements => Set<Implement>();

    public DbSet<TractorImplementAssignment> TractorImplementAssignments =>
        Set<TractorImplementAssignment>();

    public DbSet<EquipmentMaintenance> EquipmentMaintenances =>
        Set<EquipmentMaintenance>();

    public DbSet<AgriculturalProduct> AgriculturalProducts =>
        Set<AgriculturalProduct>();

    public DbSet<StockLot> StockLots => Set<StockLot>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<AgriculturalOperation> AgriculturalOperations =>
        Set<AgriculturalOperation>();

    public DbSet<Drone> Drones => Set<Drone>();

    public DbSet<FieldAlert> FieldAlerts => Set<FieldAlert>();

    public DbSet<DroneAlertAssignment> DroneAlertAssignments =>
        Set<DroneAlertAssignment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL");

        builder.Entity<EmailTwoFactorChallenge>(entity =>
        {
            entity.HasKey(challenge => challenge.Id);
            entity.Property(challenge => challenge.UserId).HasMaxLength(450).IsRequired();
            entity.Property(challenge => challenge.ProtectedCode).HasMaxLength(2048).IsRequired();
            entity.Property(challenge => challenge.RowVersion).IsRowVersion();
            entity.HasIndex(challenge => new { challenge.UserId, challenge.CreatedAt });
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(challenge => challenge.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Property>(entity =>
        {
            entity.ToTable("Properties", table =>
            {
                table.HasCheckConstraint(
                    "CK_Properties_TotalAreaHectares_Positive",
                    "[TotalAreaHectares] > 0");
                table.HasCheckConstraint(
                    "CK_Properties_Latitude_Range",
                    "[Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90");
                table.HasCheckConstraint(
                    "CK_Properties_Longitude_Range",
                    "[Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180");
            });

            entity.Property(property => property.TotalAreaHectares).HasPrecision(18, 2);
            entity.Property(property => property.Latitude).HasPrecision(9, 6);
            entity.Property(property => property.Longitude).HasPrecision(9, 6);
            entity.HasIndex(property => property.OwnerUserId);
            entity.HasAlternateKey(property => new { property.Id, property.OwnerUserId })
                .HasName("AK_Properties_Id_OwnerUserId");
            entity.HasOne(property => property.OwnerUser)
                .WithMany(user => user.Properties)
                .HasForeignKey(property => property.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Field>(entity =>
        {
            entity.ToTable("Fields", table =>
            {
                table.HasCheckConstraint(
                    "CK_Fields_AreaHectares_Positive",
                    "[AreaHectares] > 0");
                table.HasCheckConstraint(
                    "CK_Fields_Latitude_Range",
                    "[Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90");
                table.HasCheckConstraint(
                    "CK_Fields_Longitude_Range",
                    "[Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180");
                table.HasCheckConstraint(
                    "CK_Fields_HarvestAfterPlanting",
                    "[ExpectedHarvestDate] IS NULL OR [PlantingDate] IS NULL OR [ExpectedHarvestDate] >= [PlantingDate]");

                if (!Database.IsSqlite())
                {
                    table.HasCheckConstraint(
                        "CK_Fields_BoundaryCoordinates_GeoJson",
                        "[BoundaryCoordinates] IS NULL OR ISJSON([BoundaryCoordinates]) = 1");
                }
            });

            entity.Property(field => field.AreaHectares).HasPrecision(18, 2);
            entity.Property(field => field.Latitude).HasPrecision(9, 6);
            entity.Property(field => field.Longitude).HasPrecision(9, 6);
            entity.Property(field => field.BoundaryCoordinates)
                .HasColumnType(Database.IsSqlite() ? "TEXT" : "nvarchar(max)");
            entity.HasAlternateKey(field => new { field.Id, field.PropertyId })
                .HasName("AK_Fields_Id_PropertyId");
            entity.HasIndex(field => new { field.PropertyId, field.Code }).IsUnique();
            entity.HasOne(field => field.Property)
                .WithMany(property => property.Fields)
                .HasForeignKey(field => field.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Tractor>(entity =>
        {
            entity.ToTable("Tractors", table =>
            {
                table.HasCheckConstraint(
                    "CK_Tractors_ManufacturingYear",
                    "[ManufacturingYear] BETWEEN 1900 AND 2100");
                table.HasCheckConstraint(
                    "CK_Tractors_CurrentHourMeter",
                    "[CurrentHourMeter] >= 0");
                table.HasCheckConstraint(
                    "CK_Tractors_Status",
                    "[Status] BETWEEN 1 AND 4");
            });

            entity.Property(tractor => tractor.CurrentHourMeter).HasPrecision(12, 1);
            entity.HasAlternateKey(tractor => new { tractor.Id, tractor.PropertyId })
                .HasName("AK_Tractors_Id_PropertyId");
            entity.HasIndex(tractor => new { tractor.PropertyId, tractor.SerialNumber })
                .IsUnique()
                .HasFilter("[SerialNumber] IS NOT NULL");
            entity.HasOne(tractor => tractor.Property)
                .WithMany(property => property.Tractors)
                .HasForeignKey(tractor => tractor.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Implement>(entity =>
        {
            entity.ToTable("Implements", table =>
            {
                table.HasCheckConstraint(
                    "CK_Implements_Status",
                    "[Status] BETWEEN 1 AND 4");
            });

            entity.HasAlternateKey(implement => new { implement.Id, implement.PropertyId })
                .HasName("AK_Implements_Id_PropertyId");
            entity.HasIndex(implement => new { implement.PropertyId, implement.SerialNumber })
                .IsUnique()
                .HasFilter("[SerialNumber] IS NOT NULL");
            entity.HasOne(implement => implement.Property)
                .WithMany(property => property.Implements)
                .HasForeignKey(implement => implement.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TractorImplementAssignment>(entity =>
        {
            entity.ToTable("TractorImplementAssignments", table =>
            {
                table.HasCheckConstraint(
                    "CK_TractorImplementAssignments_EndAfterStart",
                    "[EndedAt] IS NULL OR [EndedAt] >= [StartedAt]");
            });

            entity.HasIndex(assignment => assignment.ImplementId)
                .IsUnique()
                .HasDatabaseName("IX_TractorImplementAssignments_ActiveImplement")
                .HasFilter("[EndedAt] IS NULL");
            entity.HasOne(assignment => assignment.Property)
                .WithMany()
                .HasForeignKey(assignment => assignment.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
            // As FKs compostas garantem no banco que os dois equipamentos são da mesma propriedade.
            entity.HasOne(assignment => assignment.Tractor)
                .WithMany(tractor => tractor.Assignments)
                .HasForeignKey(assignment => new { assignment.TractorId, assignment.PropertyId })
                .HasPrincipalKey(tractor => new { tractor.Id, tractor.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(assignment => assignment.Implement)
                .WithMany(implement => implement.Assignments)
                .HasForeignKey(assignment => new { assignment.ImplementId, assignment.PropertyId })
                .HasPrincipalKey(implement => new { implement.Id, implement.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EquipmentMaintenance>(entity =>
        {
            entity.ToTable("EquipmentMaintenances", table =>
            {
                table.HasCheckConstraint(
                    "CK_EquipmentMaintenances_ExactlyOneEquipment",
                    "([TractorId] IS NULL AND [ImplementId] IS NOT NULL) OR ([TractorId] IS NOT NULL AND [ImplementId] IS NULL)");
                table.HasCheckConstraint(
                    "CK_EquipmentMaintenances_Cost",
                    "[Cost] IS NULL OR [Cost] >= 0");
                table.HasCheckConstraint(
                    "CK_EquipmentMaintenances_HourMeter",
                    "[HourMeter] IS NULL OR [HourMeter] >= 0");
                table.HasCheckConstraint(
                    "CK_EquipmentMaintenances_HourMeterRequiresTractor",
                    "[HourMeter] IS NULL OR [TractorId] IS NOT NULL");
                table.HasCheckConstraint(
                    "CK_EquipmentMaintenances_Type",
                    "[MaintenanceType] IN (1, 2)");
            });

            entity.Property(maintenance => maintenance.Cost).HasPrecision(18, 2);
            entity.Property(maintenance => maintenance.HourMeter).HasPrecision(12, 1);
            entity.HasIndex(maintenance => new { maintenance.PropertyId, maintenance.MaintainedOn });
            entity.HasOne(maintenance => maintenance.Property)
                .WithMany()
                .HasForeignKey(maintenance => maintenance.PropertyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(maintenance => maintenance.Tractor)
                .WithMany(tractor => tractor.Maintenances)
                .HasForeignKey(maintenance => new { maintenance.TractorId, maintenance.PropertyId })
                .HasPrincipalKey(tractor => new { tractor.Id, tractor.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(maintenance => maintenance.Implement)
                .WithMany(implement => implement.Maintenances)
                .HasForeignKey(maintenance => new { maintenance.ImplementId, maintenance.PropertyId })
                .HasPrincipalKey(implement => new { implement.Id, implement.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgriculturalProduct>(entity =>
        {
            entity.ToTable("AgriculturalProducts", table =>
            {
                table.HasCheckConstraint(
                    "CK_AgriculturalProducts_Category",
                    "[Category] BETWEEN 1 AND 5");
            });

            entity.HasAlternateKey(product => new { product.Id, product.OwnerUserId })
                .HasName("AK_AgriculturalProducts_Id_OwnerUserId");
            entity.HasIndex(product => new { product.OwnerUserId, product.Name });
            entity.HasOne(product => product.OwnerUser)
                .WithMany(user => user.AgriculturalProducts)
                .HasForeignKey(product => product.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockLot>(entity =>
        {
            entity.ToTable("StockLots", table =>
            {
                table.HasCheckConstraint(
                    "CK_StockLots_AvailableQuantity",
                    "[AvailableQuantity] >= 0");
                table.HasCheckConstraint(
                    "CK_StockLots_MinimumQuantity",
                    "[MinimumQuantity] >= 0");
            });

            entity.Property(lot => lot.AvailableQuantity).HasPrecision(18, 3);
            entity.Property(lot => lot.MinimumQuantity).HasPrecision(18, 3);
            if (!Database.IsSqlite())
            {
                entity.Property(lot => lot.RowVersion).IsRowVersion();
            }
            else
            {
                entity.Property(lot => lot.RowVersion).ValueGeneratedNever();
            }
            entity.HasAlternateKey(lot => new
            {
                lot.Id,
                lot.ProductId,
                lot.PropertyId,
                lot.OwnerUserId
            })
                .HasName("AK_StockLots_Id_ProductId_PropertyId_OwnerUserId");
            entity.HasIndex(lot => new { lot.PropertyId, lot.ProductId, lot.LotNumber })
                .IsUnique();
            entity.HasIndex(lot => new { lot.OwnerUserId, lot.ExpiresOn });
            entity.HasOne(lot => lot.Product)
                .WithMany(product => product.StockLots)
                .HasForeignKey(lot => new { lot.ProductId, lot.OwnerUserId })
                .HasPrincipalKey(product => new { product.Id, product.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(lot => lot.Property)
                .WithMany(property => property.StockLots)
                .HasForeignKey(lot => new { lot.PropertyId, lot.OwnerUserId })
                .HasPrincipalKey(property => new { property.Id, property.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgriculturalOperation>(entity =>
        {
            entity.ToTable("AgriculturalOperations", table =>
            {
                table.HasCheckConstraint(
                    "CK_AgriculturalOperations_Quantity",
                    "[QuantityUsed] > 0");
                table.HasCheckConstraint(
                    "CK_AgriculturalOperations_TreatedArea",
                    "[AreaTreatedHectares] > 0");
                table.HasCheckConstraint(
                    "CK_AgriculturalOperations_Dose",
                    "[DosePerHectare] IS NULL OR [DosePerHectare] > 0");
                table.HasCheckConstraint(
                    "CK_AgriculturalOperations_Status",
                    "([Status] = 1 AND [ConfirmedAt] IS NULL) OR ([Status] = 2 AND [ConfirmedAt] IS NOT NULL)");
            });

            entity.Property(operation => operation.QuantityUsed).HasPrecision(18, 3);
            entity.Property(operation => operation.AreaTreatedHectares).HasPrecision(18, 3);
            entity.Property(operation => operation.DosePerHectare).HasPrecision(18, 3);
            if (!Database.IsSqlite())
            {
                entity.Property(operation => operation.RowVersion).IsRowVersion();
            }
            else
            {
                entity.Property(operation => operation.RowVersion).ValueGeneratedNever();
            }
            entity.HasAlternateKey(operation => new { operation.Id, operation.OwnerUserId })
                .HasName("AK_AgriculturalOperations_Id_OwnerUserId");
            entity.HasIndex(operation => new { operation.OwnerUserId, operation.OperationDate });
            entity.HasIndex(operation => new { operation.FieldId, operation.OperationDate });
            entity.HasOne(operation => operation.Property)
                .WithMany(property => property.AgriculturalOperations)
                .HasForeignKey(operation => new { operation.PropertyId, operation.OwnerUserId })
                .HasPrincipalKey(property => new { property.Id, property.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(operation => operation.Field)
                .WithMany(field => field.AgriculturalOperations)
                .HasForeignKey(operation => new { operation.FieldId, operation.PropertyId })
                .HasPrincipalKey(field => new { field.Id, field.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(operation => operation.Product)
                .WithMany(product => product.Operations)
                .HasForeignKey(operation => new { operation.ProductId, operation.OwnerUserId })
                .HasPrincipalKey(product => new { product.Id, product.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(operation => operation.StockLot)
                .WithMany(lot => lot.Operations)
                .HasForeignKey(operation => new
                {
                    operation.StockLotId,
                    operation.ProductId,
                    operation.PropertyId,
                    operation.OwnerUserId
                })
                .HasPrincipalKey(lot => new
                {
                    lot.Id,
                    lot.ProductId,
                    lot.PropertyId,
                    lot.OwnerUserId
                })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(operation => operation.Tractor)
                .WithMany(tractor => tractor.AgriculturalOperations)
                .HasForeignKey(operation => new { operation.TractorId, operation.PropertyId })
                .HasPrincipalKey(tractor => new { tractor.Id, tractor.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(operation => operation.Implement)
                .WithMany(implement => implement.AgriculturalOperations)
                .HasForeignKey(operation => new { operation.ImplementId, operation.PropertyId })
                .HasPrincipalKey(implement => new { implement.Id, implement.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("StockMovements", table =>
            {
                table.HasCheckConstraint(
                    "CK_StockMovements_BalanceAfter",
                    "[BalanceAfter] >= 0");
                table.HasCheckConstraint(
                    "CK_StockMovements_TypeAndQuantity",
                    "([Type] = 1 AND [QuantityChange] > 0) OR ([Type] = 2 AND [QuantityChange] < 0) OR ([Type] = 3 AND [QuantityChange] <> 0)");
            });

            entity.Property(movement => movement.QuantityChange).HasPrecision(18, 3);
            entity.Property(movement => movement.BalanceAfter).HasPrecision(18, 3);
            entity.HasIndex(movement => new { movement.StockLotId, movement.OccurredAt });
            entity.HasIndex(movement => movement.OperationId)
                .IsUnique()
                .HasFilter("[OperationId] IS NOT NULL");
            entity.HasOne(movement => movement.StockLot)
                .WithMany(lot => lot.Movements)
                .HasForeignKey(movement => new
                {
                    movement.StockLotId,
                    movement.ProductId,
                    movement.PropertyId,
                    movement.OwnerUserId
                })
                .HasPrincipalKey(lot => new
                {
                    lot.Id,
                    lot.ProductId,
                    lot.PropertyId,
                    lot.OwnerUserId
                })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(movement => movement.Operation)
                .WithOne(operation => operation.StockMovement)
                .HasForeignKey<StockMovement>(movement =>
                    new { movement.OperationId, movement.OwnerUserId })
                .HasPrincipalKey<AgriculturalOperation>(operation =>
                    new { operation.Id, operation.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Drone>(entity =>
        {
            entity.ToTable("Drones", table =>
            {
                table.HasCheckConstraint(
                    "CK_Drones_Status",
                    "[Status] BETWEEN 1 AND 4");
            });

            entity.HasAlternateKey(drone => new
            {
                drone.Id,
                drone.PropertyId,
                drone.OwnerUserId
            })
                .HasName("AK_Drones_Id_PropertyId_OwnerUserId");
            entity.HasIndex(drone => new { drone.PropertyId, drone.SerialNumber })
                .IsUnique()
                .HasFilter("[SerialNumber] IS NOT NULL");
            entity.HasOne(drone => drone.Property)
                .WithMany(property => property.Drones)
                .HasForeignKey(drone => new { drone.PropertyId, drone.OwnerUserId })
                .HasPrincipalKey(property => new { property.Id, property.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FieldAlert>(entity =>
        {
            entity.ToTable("FieldAlerts", table =>
            {
                table.HasCheckConstraint(
                    "CK_FieldAlerts_Category",
                    "[Category] BETWEEN 1 AND 5");
                table.HasCheckConstraint(
                    "CK_FieldAlerts_Severity",
                    "[Severity] BETWEEN 1 AND 3");
                table.HasCheckConstraint(
                    "CK_FieldAlerts_Status",
                    "([Status] IN (1, 2) AND [ResolvedAt] IS NULL) OR ([Status] = 3 AND [ResolvedAt] IS NOT NULL)");
            });

            if (!Database.IsSqlite())
            {
                entity.Property(alert => alert.RowVersion).IsRowVersion();
            }
            else
            {
                entity.Property(alert => alert.RowVersion).ValueGeneratedNever();
            }
            entity.HasAlternateKey(alert => new
            {
                alert.Id,
                alert.PropertyId,
                alert.OwnerUserId
            })
                .HasName("AK_FieldAlerts_Id_PropertyId_OwnerUserId");
            entity.HasIndex(alert => new { alert.OwnerUserId, alert.Status, alert.ReportedAt });
            entity.HasOne(alert => alert.Property)
                .WithMany(property => property.FieldAlerts)
                .HasForeignKey(alert => new { alert.PropertyId, alert.OwnerUserId })
                .HasPrincipalKey(property => new { property.Id, property.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(alert => alert.Field)
                .WithMany(field => field.Alerts)
                .HasForeignKey(alert => new { alert.FieldId, alert.PropertyId })
                .HasPrincipalKey(field => new { field.Id, field.PropertyId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DroneAlertAssignment>(entity =>
        {
            entity.ToTable("DroneAlertAssignments", table =>
            {
                table.HasCheckConstraint(
                    "CK_DroneAlertAssignments_CompletedAfterAssigned",
                    "[CompletedAt] IS NULL OR [CompletedAt] >= [AssignedAt]");
            });

            entity.HasIndex(assignment => assignment.FieldAlertId)
                .IsUnique();
            entity.HasIndex(assignment => new
            {
                assignment.DroneId,
                assignment.PropertyId,
                assignment.OwnerUserId
            })
                .IsUnique()
                .HasFilter("[CompletedAt] IS NULL")
                .HasDatabaseName("IX_DroneAlertAssignments_ActiveDrone");
            entity.HasOne(assignment => assignment.Property)
                .WithMany()
                .HasForeignKey(assignment => new { assignment.PropertyId, assignment.OwnerUserId })
                .HasPrincipalKey(property => new { property.Id, property.OwnerUserId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(assignment => assignment.FieldAlert)
                .WithMany(alert => alert.DroneAssignments)
                .HasForeignKey(assignment => new
                {
                    assignment.FieldAlertId,
                    assignment.PropertyId,
                    assignment.OwnerUserId
                })
                .HasPrincipalKey(alert => new
                {
                    alert.Id,
                    alert.PropertyId,
                    alert.OwnerUserId
                })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(assignment => assignment.Drone)
                .WithMany(drone => drone.AlertAssignments)
                .HasForeignKey(assignment => new
                {
                    assignment.DroneId,
                    assignment.PropertyId,
                    assignment.OwnerUserId
                })
                .HasPrincipalKey(drone => new
                {
                    drone.Id,
                    drone.PropertyId,
                    drone.OwnerUserId
                })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
