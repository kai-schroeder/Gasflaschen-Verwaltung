using Gasflaschen.Core.Abstractions;
using Gasflaschen.Data.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Gasflaschen.Data;

public static class ServiceCollectionExtensions
{
    /// <summary>Registriert Datenbank, Sicherung und Repositories.</summary>
    public static IServiceCollection AddGasflaschenData(this IServiceCollection services, DatabaseOptions? options = null)
    {
        options ??= DatabaseOptions.Default();
        var connectionString = new SqliteConnectionStringBuilder { DataSource = options.DatabasePath }.ToString();

        services.AddSingleton(options);
        services.AddDbContextFactory<GasflaschenDbContext>(o => o.UseSqlite(connectionString));
        services.AddSingleton<DatabaseBackupService>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddSingleton<ICustomerRepository, CustomerRepository>();
        services.AddSingleton<ICylinderTypeRepository, CylinderTypeRepository>();
        services.AddSingleton<IMovementRepository, MovementRepository>();
        return services;
    }
}
