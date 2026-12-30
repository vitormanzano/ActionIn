using ActionIn.Core.Data;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Tests.UnitTests.Infrastructure;

public class FakeUnitOfWork(Result? result = null) : IUnitOfWork
{
    private readonly Result _result = result ?? Result.Success();

    public int CommitCalls { get; private set; }

    public Task<Result> Commit(CancellationToken cancellationToken = default)
    {
        CommitCalls++;
        return Task.FromResult(_result);
    }
}
