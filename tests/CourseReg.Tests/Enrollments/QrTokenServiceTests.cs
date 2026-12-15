using System.Text;
using System.Text.Json;
using CourseReg.Application.Enrollments;
using CourseReg.Domain.Exceptions;
using CourseReg.Infrastructure.Enrollments;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace CourseReg.Tests.Enrollments;

public class QrTokenServiceTests
{
    private const string ValidSecret = "qr-test-secret-key-at-least-32-bytes-long-12345";

    private static QrTokenService CreateService(DateTimeOffset now, string secret = ValidSecret, int expiryMinutes = 15)
        => new(
            Options.Create(new QrSettings { Secret = secret, ExpiryMinutes = expiryMinutes }),
            new MutableTimeProvider(now));

    [Fact]
    public void GenerateAndValidate_ValidToken_ReturnsExpectedPayload()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var service = CreateService(now);
        var enrollmentId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();

        var generated = service.GenerateToken(enrollmentId, studentId, sectionId);
        var payload = service.ValidateToken(generated.Token);

        payload.EnrollmentId.Should().Be(enrollmentId);
        payload.StudentId.Should().Be(studentId);
        payload.SectionId.Should().Be(sectionId);
        generated.ExpiresAt.Should().Be(now.AddMinutes(15).UtcDateTime);
        payload.Exp.Should().Be(now.AddMinutes(15).ToUnixTimeSeconds());
    }

    [Fact]
    public void ValidateToken_TamperedPayload_ThrowsDomainException()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var service = CreateService(now);
        var generated = service.GenerateToken(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var parts = generated.Token.Split('.');

        var tamperedPayload = new QrTokenPayload(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), now.AddHours(1).ToUnixTimeSeconds());
        var tamperedJson = JsonSerializer.Serialize(tamperedPayload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var tamperedEncodedPayload = Convert.ToBase64String(Encoding.UTF8.GetBytes(tamperedJson))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

        var tamperedToken = $"{tamperedEncodedPayload}.{parts[1]}";

        FluentActions.Invoking(() => service.ValidateToken(tamperedToken))
            .Should().Throw<DomainException>()
            .WithMessage("*signature*");
    }

    [Fact]
    public void ValidateToken_TamperedSignature_ThrowsDomainException()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var service = CreateService(now);
        var generated = service.GenerateToken(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var parts = generated.Token.Split('.');
        var alteredSig = parts[1][..^1] + (parts[1][^1] == 'A' ? 'B' : 'A');

        FluentActions.Invoking(() => service.ValidateToken($"{parts[0]}.{alteredSig}"))
            .Should().Throw<DomainException>();
    }

    [Fact]
    public void ValidateToken_ExpiredToken_ThrowsDomainException()
    {
        var start = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var timeProvider = new MutableTimeProvider(start);
        var service = new QrTokenService(
            Options.Create(new QrSettings { Secret = ValidSecret, ExpiryMinutes = 5 }),
            timeProvider);

        var generated = service.GenerateToken(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        timeProvider.SetUtcNow(start.AddMinutes(5));

        FluentActions.Invoking(() => service.ValidateToken(generated.Token))
            .Should().Throw<DomainException>()
            .WithMessage("*expired*");
    }

    [Fact]
    public void GenerateToken_ShortSecret_ThrowsInvalidOperationException()
    {
        var service = CreateService(DateTimeOffset.UtcNow, secret: "short-secret");

        FluentActions.Invoking(() => service.GenerateToken(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))
            .Should().Throw<InvalidOperationException>();
    }

    private sealed class MutableTimeProvider(DateTimeOffset current) : TimeProvider
    {
        private DateTimeOffset _current = current;
        public void SetUtcNow(DateTimeOffset value) => _current = value;
        public override DateTimeOffset GetUtcNow() => _current;
    }
}
