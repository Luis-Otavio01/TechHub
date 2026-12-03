using System.Data;
using AgroVisionHub.Data;
using AgroVisionHub.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Services.Agriculture;

public enum OperationConfirmationStatus
{
    Confirmed,
    NotFound,
    AlreadyConfirmed,
    InsufficientStock,
    ExpiredStock,
    Conflict
}

public sealed class AgriculturalOperationService(ApplicationDbContext dbContext)
{
    public async Task<OperationConfirmationStatus> ConfirmAsync(
        string ownerUserId,
        int operationId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var operation = await dbContext.AgriculturalOperations.SingleOrDefaultAsync(
            item => item.Id == operationId && item.OwnerUserId == ownerUserId,
            cancellationToken);
        if (operation is null)
        {
            return OperationConfirmationStatus.NotFound;
        }

        if (operation.Status != AgriculturalOperationStatus.Draft)
        {
            return OperationConfirmationStatus.AlreadyConfirmed;
        }

        var lot = await dbContext.StockLots.SingleOrDefaultAsync(
            item => item.Id == operation.StockLotId
                && item.ProductId == operation.ProductId
                && item.PropertyId == operation.PropertyId
                && item.OwnerUserId == ownerUserId,
            cancellationToken);
        if (lot is null)
        {
            return OperationConfirmationStatus.NotFound;
        }

        if (lot.ExpiresOn.HasValue && lot.ExpiresOn.Value < DateOnly.FromDateTime(DateTime.Today))
        {
            return OperationConfirmationStatus.ExpiredStock;
        }

        if (!StockQuantityRules.TryCalculateDelta(
                StockMovementType.Exit,
                operation.QuantityUsed,
                out var quantityChange)
            || !StockQuantityRules.TryApplyDelta(
                lot.AvailableQuantity,
                quantityChange,
                out var newBalance))
        {
            return OperationConfirmationStatus.InsufficientStock;
        }

        var now = DateTimeOffset.UtcNow;
        lot.AvailableQuantity = newBalance;
        operation.Status = AgriculturalOperationStatus.Confirmed;
        operation.ConfirmedAt = now;
        dbContext.StockMovements.Add(new StockMovement
        {
            OwnerUserId = operation.OwnerUserId,
            PropertyId = operation.PropertyId,
            ProductId = operation.ProductId,
            StockLotId = lot.Id,
            OperationId = operation.Id,
            Type = StockMovementType.Exit,
            QuantityChange = quantityChange,
            BalanceAfter = newBalance,
            Reason = $"Aplicação agrícola #{operation.Id}",
            OccurredAt = now
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return OperationConfirmationStatus.Confirmed;
        }
        catch (DbUpdateConcurrencyException)
        {
            return OperationConfirmationStatus.Conflict;
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            return OperationConfirmationStatus.Conflict;
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
