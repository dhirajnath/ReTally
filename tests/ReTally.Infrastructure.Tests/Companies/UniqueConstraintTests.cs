using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReTally.Application.Abstractions;
using ReTally.Application.Common;
using ReTally.Domain.Companies;
using ReTally.Infrastructure.Persistence;
using ReTally.Infrastructure.Tests.TestSupport;

namespace ReTally.Infrastructure.Tests.Companies;

public class UniqueConstraintTests
{
    [Fact]
    public async Task The_unique_company_index_surfaces_as_a_typed_conflict_and_rolls_back()
    {
        await using var database = await SqliteTestDatabase.CreateAsync();

        var details = new CompanyDetails
        {
            Name = "Acme Traders",
            BooksBeginDate = new DateOnly(2026, 4, 1),
        };

        await Assert.ThrowsAsync<UniqueConstraintViolationException>(() =>
            database.RunAsync(provider =>
            {
                var repository = provider.GetRequiredService<ICompanyRepository>();
                var unitOfWork = provider.GetRequiredService<IUnitOfWork>();

                return unitOfWork.ExecuteAsync<bool>(
                    _ =>
                    {
                        // Bypasses the friendly pre-check so the SQLite unique index is what rejects it.
                        repository.Add(Company.Create(details, DateTime.UtcNow));
                        repository.Add(Company.Create(details, DateTime.UtcNow));
                        return Task.FromResult(true);
                    });
            }));

        var companies = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>().Companies.CountAsync());
        var auditEntries = await database.RunAsync(provider =>
            provider.GetRequiredService<ReTallyDbContext>().AuditEntries.CountAsync());

        Assert.Equal(0, companies);
        Assert.Equal(0, auditEntries);
    }
}
