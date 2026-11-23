using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Villsource.FSH.Modules.Employees.Data;

public sealed partial class EmployeesDbInitializer(
    EmployeesDbContext dbContext,
    ILogger<EmployeesDbInitializer> logger) : IDbInitializer
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        if ((await dbContext.Database.GetPendingMigrationsAsync(cancellationToken).ConfigureAwait(false)).Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken).ConfigureAwait(false);
            LogMigrationsApplied();
        }
    }

    public Task SeedAsync(CancellationToken cancellationToken)
    {
        LogSeedSkipped();
        return Task.CompletedTask;
    }

    [LoggerMessage(LogLevel.Information, "[Employees] applied migrations")]
    partial void LogMigrationsApplied();

    [LoggerMessage(LogLevel.Debug, "[Employees] no default seed data configured")]
    partial void LogSeedSkipped();
}
