using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Domain.Events.AccountUsernameChanged;

public class AccountUsernameChangedEvent : DomainEvent
{
    public string NewUsername { get; }

    public AccountUsernameChangedEvent(Guid aggregateId, string username) : base(aggregateId)
    {
        NewUsername = username;
    }
}


