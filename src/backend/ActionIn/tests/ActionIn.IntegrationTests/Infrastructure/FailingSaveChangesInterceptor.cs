using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ActionIn.IntegrationTests.Infrastructure;

/// <summary>
/// Simulates the database failing at commit time. A DbUpdateException without a PostgresException
/// inside does not match the catch filter in AuthenticationContext.Commit, so it escapes as a real
/// outage would.
/// </summary>
public sealed class FailingSaveChangesInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
        => throw new DbUpdateException("Simulated failure while saving changes.");
}
