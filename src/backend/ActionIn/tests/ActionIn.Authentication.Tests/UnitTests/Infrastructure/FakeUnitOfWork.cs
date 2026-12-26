using ActionIn.Core.Data;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Tests.UnitTests.Infrastructure;

public class FakeUnitOfWork(Result? result = null) : IUnitOfWork
{
    private readonly Result _result = result ?? Result.Success();

    public Task<Result> Commit(CancellationToken cancellationToken = default)
        => Task.FromResult(_result);
}
