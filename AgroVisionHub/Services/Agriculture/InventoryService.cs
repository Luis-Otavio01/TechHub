using System.Data;
using AgroVisionHub.Data;
using AgroVisionHub.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Services.Agriculture;

public enum InventoryMutationStatus
{
    Succeeded,
    NotFound,
    InvalidInput,
    InsufficientStock,
    ExpiredStock,
    Conflict
}

public sealed record InventoryMutationResult(
    InventoryMutationStatus Status,
    int? StockLotId = null);

public sealed class InventoryService(ApplicationDbContext dbContext)
{
    public async Task<InventoryMutationResult> ReceiveAsync(
        string ownerUserId,
        int propertyId,
        int productId,
        string lotNumber,
        decimal quantity,
        decimal minimumQuantity,
        DateOnly? expiresOn,
        string? storageLocation,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0
            || quantity > StockQuantityRules.MaximumStockQuantity
            || minimumQuantity < 0
            || minimumQuantity > StockQuantityRules.MaximumStockQuantity
            || string.IsNullOrWhiteSpace(lotNumber)
            || string.IsNullOrWhiteSpace(reason))
        {
            return new InventoryMutationResult(InventoryMutationStatus.InvalidInput);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var productExists = await dbContext.AgriculturalProducts.AnyAsync(
            product => product.Id == productId && product.OwnerUserId == ownerUserId,
            cancellationToken);
        var propertyExists = await dbContext.Properties.AnyAsync(
            property => property.Id == propertyId && property.OwnerUserId == ownerUserId,
            cancellationToken);
        if (!productExists || !propertyExists)
        {
            return new InventoryMutationResult(InventoryMutationStatus.NotFound);
        }

        var duplicateLot = await dbContext.StockLots.AnyAsync(
            lot => lot.PropertyId == propertyId
                && lot.ProductId == productId
                && lot.LotNumber == lotNumber.Trim(),
            cancellationToken);
        if (duplicateLot)
        {
            return new InventoryMutationResult(InventoryMutationStatus.Conflict);
        }

        var lot = new StockLot
        {
            OwnerUserId = ownerUserId,
            PropertyId = propertyId,
            ProductId = productId,
            LotNumber = lotNumber.Trim(),
            AvailableQuantity = quantity,
            MinimumQuantity = minimumQuantity,
            ExpiresOn = expiresOn,
            StorageLocation = NormalizeOptional(storageLocation),
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.StockLots.Add(lot);
        dbContext.StockMovements.Add(new StockMovement
        {
            OwnerUserId = ownerUserId,
            PropertyId = propertyId,
            ProductId = productId,
            StockLot = lot,
            Type = StockMovementType.Entry,
            QuantityChange = quantity,
            BalanceAfter = quantity,
            Reason = reason.Trim(),
            OccurredAt = DateTimeOffset.UtcNow
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new InventoryMutationResult(InventoryMutationStatus.Succeeded, lot.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new InventoryMutationResult(InventoryMutationStatus.Conflict);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            return new InventoryMutationResult(InventoryMutationStatus.Conflict);
        }
    }

    public async Task<InventoryMutationResult> MoveAsync(
        string ownerUserId,
        int stockLotId,
        StockMovementType type,
        decimal quantity,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (!StockQuantityRules.TryCalculateDelta(type, quantity, out var delta)
            || string.IsNullOrWhiteSpace(reason))
        {
            return new InventoryMutationResult(InventoryMutationStatus.InvalidInput);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var lot = await dbContext.StockLots.SingleOrDefaultAsync(
            item => item.Id == stockLotId
                && item.OwnerUserId == ownerUserId
                && item.Property.OwnerUserId == ownerUserId,
            cancellationToken);
        if (lot is null)
        {
            return new InventoryMutationResult(InventoryMutationStatus.NotFound);
        }

        if (!StockQuantityRules.TryApplyDelta(lot.AvailableQuantity, delta, out var newBalance))
        {
            return new InventoryMutationResult(
                delta < 0
                    ? InventoryMutationStatus.InsufficientStock
                    : InventoryMutationStatus.InvalidInput);
        }

        lot.AvailableQuantity = newBalance;
        dbContext.StockMovements.Add(new StockMovement
        {
            OwnerUserId = lot.OwnerUserId,
            PropertyId = lot.PropertyId,
            ProductId = lot.ProductId,
            StockLotId = lot.Id,
            Type = type,
            QuantityChange = delta,
            BalanceAfter = newBalance,
            Reason = reason.Trim(),
            OccurredAt = DateTimeOffset.UtcNow
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new InventoryMutationResult(InventoryMutationStatus.Succeeded, lot.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new InventoryMutationResult(InventoryMutationStatus.Conflict);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            return new InventoryMutationResult(InventoryMutationStatus.Conflict);
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
