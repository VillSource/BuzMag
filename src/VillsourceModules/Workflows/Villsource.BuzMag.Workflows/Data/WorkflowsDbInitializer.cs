using FSH.Framework.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Villsource.BuzMag.Workflows.Data;

public sealed class WorkflowsDbInitializer(WorkflowsDbContext db) : IDbInitializer
{
    public Task MigrateAsync(CancellationToken cancellationToken) => db.Database.MigrateAsync(cancellationToken);
    public Task SeedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
