using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Repositories;
using StockFlow.Application.Models;
using StockFlow.Core;

namespace StockFlow.Infrastructure.Repositories;

public sealed class DashboardRepository(StockFlowDbContext db) : IDashboardRepository
{
    public async Task<DashboardResponse> GetAsync(CancellationToken cancellationToken = default)
    {
        var globalThreshold = await db.InventorySettingsSet
            .AsNoTracking()
            .Where(settings => settings.Id == InventorySettings.DefaultId)
            .Select(settings => settings.GlobalLowStockThreshold)
            .SingleOrDefaultAsync(cancellationToken);
        var products = await db.ProductsSet.CountAsync(product => product.IsActive, cancellationToken);
        var lowStock = await db.ProductsSet.CountAsync(
            product => product.IsActive && product.StockOnHand > 0 &&
                product.StockOnHand <= (product.ReorderLevel >= globalThreshold ? product.ReorderLevel : globalThreshold),
            cancellationToken);
        var outOfStock = await db.ProductsSet.CountAsync(
            product => product.IsActive && product.StockOnHand <= 0,
            cancellationToken);
        var totalUnits = await db.ProductsSet
            .Where(product => product.IsActive)
            .SumAsync(product => (decimal?)product.StockOnHand, cancellationToken) ?? 0;
        var purchases = await db.PurchaseOrders.CountAsync(
            order => order.Status == PurchaseOrderStatus.Submitted ||
                order.Status == PurchaseOrderStatus.Approved,
            cancellationToken);
        var salesToday = await db.SalesOrders
            .Where(order => order.Status == SalesOrderStatus.Completed &&
                order.CompletedAt != null &&
                order.CompletedAt.Value.Date == DateTime.UtcNow.Date)
            .SumAsync(order => order.Items.Sum(item => item.Quantity * item.UnitPrice), cancellationToken);
        return new DashboardResponse(
            products,
            lowStock,
            purchases,
            salesToday,
            Math.Max(products - lowStock - outOfStock, 0),
            outOfStock,
            totalUnits);
    }

    public async Task<IReadOnlyList<DashboardActivityDayResponse>> GetDailyMovementTotalsAsync(
        DateTime fromUtc,
        string ianaTimeZone,
        CancellationToken cancellationToken = default)
    {
        var days = await db.StockMovements
            .AsNoTracking()
            .Where(movement => movement.CreatedAt >= fromUtc)
            // Npgsql translates this to "created_at AT TIME ZONE @zone", so days follow the viewer's calendar.
            .GroupBy(movement => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(movement.CreatedAt, ianaTimeZone).Date)
            .Select(day => new
            {
                Date = day.Key,
                Inbound = day.Sum(movement =>
                    movement.Type == StockMovementType.GoodsReceipt || movement.Type == StockMovementType.AdjustmentIn
                        ? movement.Quantity
                        : 0),
                Outbound = day.Sum(movement =>
                    movement.Type == StockMovementType.Sale || movement.Type == StockMovementType.AdjustmentOut
                        ? movement.Quantity
                        : 0)
            })
            .ToListAsync(cancellationToken);

        return days
            .Select(day => new DashboardActivityDayResponse(DateOnly.FromDateTime(day.Date), day.Inbound, day.Outbound))
            .ToArray();
    }

}
