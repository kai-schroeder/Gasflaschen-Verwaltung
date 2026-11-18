using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Gasflaschen.Data.Repositories;

public sealed class MovementRepository(IDbContextFactory<GasflaschenDbContext> factory) : IMovementRepository
{
    public async Task<IReadOnlyList<Movement>> GetForCustomerAsync(int customerId, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.Movements.AsNoTracking()
            .Where(m => m.CustomerId == customerId)
            .OrderBy(m => m.Date).ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Movement>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.Movements.AsNoTracking()
            .OrderBy(m => m.Date).ThenBy(m => m.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Movement movement, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.Movements.Add(movement);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IEnumerable<Movement> movements, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.Movements.AddRange(movements);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task CancelAsync(int movementId, string? reason, DateTime cancelledAtUtc, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var movement = await db.Movements.FirstOrDefaultAsync(m => m.Id == movementId, cancellationToken)
                       ?? throw new InvalidOperationException($"Bewegung {movementId} wurde nicht gefunden.");

        if (movement.IsCancelled)
            return;

        movement.IsCancelled = true;
        movement.CancelledAtUtc = cancelledAtUtc;
        movement.CancelReason = reason;
        await db.SaveChangesAsync(cancellationToken);
    }
}
