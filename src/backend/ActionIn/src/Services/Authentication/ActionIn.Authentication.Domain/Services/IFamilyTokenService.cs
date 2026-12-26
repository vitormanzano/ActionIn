namespace ActionIn.Authentication.Domain.Services;

public interface IFamilyTokenService
{
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct = default);
}


