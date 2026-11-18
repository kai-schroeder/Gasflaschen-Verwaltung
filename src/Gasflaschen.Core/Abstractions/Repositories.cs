using Gasflaschen.Core.Models;

namespace Gasflaschen.Core.Abstractions;

// Schnittstellen für den Datenzugriff. Die Implementierung (EF Core + SQLite) folgt im Projekt Gasflaschen.Data.

public interface ICustomerRepository
{
    Task<IReadOnlyList<Customer>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Customer?> GetAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);
    Task UpdateAsync(Customer customer, CancellationToken cancellationToken = default);
}

public interface ICylinderTypeRepository
{
    Task<IReadOnlyList<CylinderType>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(CylinderType type, CancellationToken cancellationToken = default);
    Task UpdateAsync(CylinderType type, CancellationToken cancellationToken = default);
}

public interface IMovementRepository
{
    /// <summary>Alle Bewegungen eines Kunden, einschließlich stornierter.</summary>
    Task<IReadOnlyList<Movement>> GetForCustomerAsync(int customerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Movement>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Movement movement, CancellationToken cancellationToken = default);

    /// <summary>Speichert mehrere Bewegungen gemeinsam (alles oder nichts).</summary>
    Task AddRangeAsync(IEnumerable<Movement> movements, CancellationToken cancellationToken = default);

    /// <summary>Storniert eine Bewegung (kein Löschen).</summary>
    Task CancelAsync(int movementId, string? reason, DateTime cancelledAtUtc, CancellationToken cancellationToken = default);
}
