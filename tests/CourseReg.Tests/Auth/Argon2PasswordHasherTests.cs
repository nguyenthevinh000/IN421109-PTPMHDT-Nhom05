using CourseReg.Infrastructure.Auth;
using FluentAssertions;

namespace CourseReg.Tests.Auth;

public class Argon2PasswordHasherTests
{
    private readonly Argon2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_UsesRequiredArgon2idParametersAndUniqueSalt()
    {
        var hash1 = _hasher.Hash("StrongPass123!");
        var hash2 = _hasher.Hash("StrongPass123!");

        hash1.Should().StartWith("$argon2id$v=19$m=65536,t=3,p=2$");
        hash1.Should().NotBe(hash2);
        _hasher.Verify("StrongPass123!", hash1).Should().BeTrue();
        _hasher.Verify("StrongPass123!", hash2).Should().BeTrue();
    }

    [Fact]
    public void Verify_WrongOrMalformedInput_ReturnsFalse()
    {
        var hash = _hasher.Hash("CorrectPass123!");

        _hasher.Verify("WrongPass123!", hash).Should().BeFalse();
        _hasher.Verify("CorrectPass123!", "not-a-valid-hash").Should().BeFalse();
        _hasher.Verify("", hash).Should().BeFalse();
    }
}
