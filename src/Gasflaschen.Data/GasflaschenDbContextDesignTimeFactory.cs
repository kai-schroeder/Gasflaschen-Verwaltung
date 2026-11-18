using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Gasflaschen.Data;

/// <summary>Wird nur von den EF-Werkzeugen (dotnet ef migrations ...) verwendet.</summary>
public sealed class GasflaschenDbContextDesignTimeFactory : IDesignTimeDbContextFactory<GasflaschenDbContext>
{
    public GasflaschenDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<GasflaschenDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;
        return new GasflaschenDbContext(options);
    }
}
