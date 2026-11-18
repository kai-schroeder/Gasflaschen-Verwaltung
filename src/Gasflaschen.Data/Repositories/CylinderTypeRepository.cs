using Gasflaschen.Core.Abstractions;
using Gasflaschen.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Gasflaschen.Data.Repositories;

public sealed class CylinderTypeRepository(IDbContextFactory<GasflaschenDbContext> factory) : ICylinderTypeRepository
{
    public async Task<IReadOnlyList<CylinderType>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.CylinderTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(CylinderType type, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.CylinderTypes.Add(type);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(CylinderType type, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        db.CylinderTypes.Update(type);
        await db.SaveChangesAsync(cancellationToken);
    }
}
