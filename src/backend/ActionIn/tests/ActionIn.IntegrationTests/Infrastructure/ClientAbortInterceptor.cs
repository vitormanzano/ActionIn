using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ActionIn.IntegrationTests.Infrastructure;

/// <summary>
/// Simulates the client disconnecting right before the save. The client gets its exception at once, while the
/// server is still working, so the test must await <see cref="SaveFinished"/> before reading the database.
/// </summary>
public sealed class ClientAbortInterceptor(CancellationTokenSource client) : SaveChangesInterceptor
{
    private readonly TaskCompletionSource _saveFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task SaveFinished => _saveFinished.Task.WaitAsync(TimeSpan.FromSeconds(10));

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        client.Cancel();
        return ValueTask.FromResult(result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        _saveFinished.TrySetResult();
        return ValueTask.FromResult(result);
    }

    public override Task SaveChangesCanceledAsync(DbContextEventData eventData, CancellationToken cancellationToken = default)
    {
        _saveFinished.TrySetResult();
        return Task.CompletedTask;
    }
}
