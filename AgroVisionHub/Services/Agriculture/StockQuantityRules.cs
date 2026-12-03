using AgroVisionHub.Models.Entities;

namespace AgroVisionHub.Services.Agriculture;

public static class StockQuantityRules
{
    public const decimal MaximumStockQuantity = 999999999999999.999m;

    public static bool TryCalculateDelta(
        StockMovementType type,
        decimal quantity,
        out decimal quantityChange)
    {
        quantityChange = 0;
        if (quantity is > MaximumStockQuantity or < -MaximumStockQuantity)
        {
            return false;
        }

        switch (type)
        {
            case StockMovementType.Entry when quantity > 0:
                quantityChange = quantity;
                return true;
            case StockMovementType.Exit when quantity > 0:
                quantityChange = -quantity;
                return true;
            case StockMovementType.Adjustment when quantity != 0:
                quantityChange = quantity;
                return true;
            default:
                return false;
        }
    }

    public static bool TryApplyDelta(
        decimal currentBalance,
        decimal quantityChange,
        out decimal newBalance)
    {
        newBalance = 0;
        if (currentBalance < 0
            || currentBalance > MaximumStockQuantity
            || quantityChange is > MaximumStockQuantity or < -MaximumStockQuantity)
        {
            return false;
        }

        if (quantityChange < 0 && currentBalance < -quantityChange)
        {
            return false;
        }

        if (quantityChange > 0 && currentBalance > MaximumStockQuantity - quantityChange)
        {
            return false;
        }

        newBalance = currentBalance + quantityChange;
        return true;
    }
}
