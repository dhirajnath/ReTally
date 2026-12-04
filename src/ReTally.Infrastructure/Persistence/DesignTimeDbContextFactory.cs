using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ReTally.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c> so migrations can be generated without starting the UI.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ReTallyDbContext>
{
    public ReTallyDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ReTallyDbContext>()
            .UseSqlite("Data Source=retally-design.db")
            .Options;

        return new ReTallyDbContext(options);
    }
}
