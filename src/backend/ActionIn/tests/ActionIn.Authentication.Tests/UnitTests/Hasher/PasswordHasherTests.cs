using ActionIn.Authentication.Domain.Hasher;

namespace ActionIn.Authentication.Tests.UnitTests.Hasher;

public class PasswordHasherTests
{
    // Generated outside PasswordHasher, with Python:
    // hashlib.pbkdf2_hmac("sha512", b"Secret123", salt, 220_000, dklen=32)
    private const string FixedHash = "65FBF18DB7D92188E7F391C71D57800B8A9B13224DDAAADFADA90696381454A9-2151B8FC65B1085070CE942FA57C5ED4";

    [Fact]
    public void Hash_CreatesAValidHash_withHyphen()
    {
        var hasher = new PasswordHasher();

        var hashedPassword = hasher.Hash("vitor@123");

        Assert.Contains("-", hashedPassword);
    }

    [Fact]
    public void Hash_SamePasswords_ShouldGenerateDifferentHashes()
    {
        var hasher = new PasswordHasher();

        var hashedPassword1 = hasher.Hash("vitor@123");
        var hashedPassword2 = hasher.Hash("vitor@123");

        Assert.NotEqual(hashedPassword1, hashedPassword2);
    }

    [Fact]
    public void Hash_DifferentPasswords_ShouldGenerateDifferentHashes()
    {
        var hasher = new PasswordHasher();

        var hashedPassword1 = hasher.Hash("vitor@123");
        var hashedPassword2 = hasher.Hash("manzano@123");

        Assert.NotEqual(hashedPassword1, hashedPassword2);
    }

    [Fact]
    public void Verify_HashGeneratedOutsideHasher_ShouldReturnTrue()
    {
        var hasher = new PasswordHasher();

        var result = hasher.Verify("Secret123", FixedHash);

        Assert.True(result);
    }

    [Fact]
    public void Verify_CorrectPassword_ShouldReturnTrue()
    {
        var hasher = new PasswordHasher();

        var hashedPassword1 = hasher.Hash("vitor@123");
        var correctPassword = hasher.Verify("vitor@123", hashedPassword1);

        Assert.True(correctPassword);
    }

    [Fact]
    public void Verify_WrongPassword_ShouldReturnFalse()
    {
        var hasher = new PasswordHasher();

        var hashedPassword1 = hasher.Hash("vitor@123");
        var wrongPassword = hasher.Verify("manzano@123", hashedPassword1);

        Assert.False(wrongPassword);
    }
}
