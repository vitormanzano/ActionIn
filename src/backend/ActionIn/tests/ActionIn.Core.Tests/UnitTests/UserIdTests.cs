using ActionIn.Core.DomainObjects;

namespace ActionIn.Core.Tests.UnitTests;

public class UserIdTests
{
    [Fact]
    public void Create_NonEmptyGuid_KeepsTheValue()
    {
        var guid = Guid.NewGuid();

        var userId = UserId.Create(guid);

        Assert.Equal(guid, userId.Value);
    }

    [Fact]
    public void Create_EmptyGuid_Throws()
    {
        Assert.Throws<ArgumentException>(() => UserId.Create(Guid.Empty));
    }

    [Fact]
    public void Equals_SameGuid_ReturnsTrue()
    {
        var guid = Guid.NewGuid();

        Assert.Equal(UserId.Create(guid), UserId.Create(guid));
    }

    [Fact]
    public void Equals_DifferentGuid_ReturnsFalse()
    {
        Assert.NotEqual(UserId.Create(Guid.NewGuid()), UserId.Create(Guid.NewGuid()));
    }

    [Fact]
    public void TryParse_ValidGuid_ReturnsTrueAndTheUserId()
    {
        var guid = Guid.NewGuid();

        var parsed = UserId.TryParse(guid.ToString(), out var userId);

        Assert.True(parsed);
        Assert.Equal(guid, userId.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void TryParse_InvalidValue_ReturnsFalse(string? value)
    {
        var parsed = UserId.TryParse(value, out var userId);

        Assert.False(parsed);
        Assert.Equal(default, userId);
    }

    [Fact]
    public void ToString_ReturnsTheGuid()
    {
        var guid = Guid.NewGuid();

        Assert.Equal(guid.ToString(), UserId.Create(guid).ToString());
    }
}
