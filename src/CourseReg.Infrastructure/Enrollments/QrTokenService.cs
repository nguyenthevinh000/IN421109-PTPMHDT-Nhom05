using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CourseReg.Application.Enrollments;
using CourseReg.Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace CourseReg.Infrastructure.Enrollments;

public class QrTokenService(
    IOptions<QrSettings> options,
    TimeProvider? timeProvider = null) : IQrTokenService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly QrSettings _settings = options.Value;
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public GeneratedQrToken GenerateToken(Guid enrollmentId, Guid studentId, Guid sectionId)
    {
        if (enrollmentId == Guid.Empty || studentId == Guid.Empty || sectionId == Guid.Empty)
            throw new DomainException("Enrollment, student, and section ids are required to generate a QR token.");

        var keyBytes = GetValidatedKey();
        var now = _timeProvider.GetUtcNow();
        var expiryMinutes = _settings.ExpiryMinutes > 0 ? _settings.ExpiryMinutes : 15;
        var expiresAt = now.AddMinutes(expiryMinutes);
        var exp = expiresAt.ToUnixTimeSeconds();

        var payload = new QrTokenPayload(enrollmentId, studentId, sectionId, exp);
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var encodedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(json));
        var signature = ComputeHmac(keyBytes, encodedPayload);
        var encodedSignature = Base64UrlEncode(signature);

        return new GeneratedQrToken($"{encodedPayload}.{encodedSignature}", expiresAt.UtcDateTime);
    }

    public QrTokenPayload ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new DomainException("QR token is required.");

        var parts = token.Split('.');
        if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
            throw new DomainException("Invalid QR token format.");

        var keyBytes = GetValidatedKey();
        var expectedSignature = ComputeHmac(keyBytes, parts[0]);

        byte[] actualSignature;
        try
        {
            actualSignature = Base64UrlDecode(parts[1]);
        }
        catch (FormatException)
        {
            throw new DomainException("Invalid QR token signature.");
        }

        if (actualSignature.Length != expectedSignature.Length ||
            !CryptographicOperations.FixedTimeEquals(expectedSignature, actualSignature))
        {
            throw new DomainException("Invalid QR token signature.");
        }

        QrTokenPayload? payload;
        try
        {
            var jsonBytes = Base64UrlDecode(parts[0]);
            payload = JsonSerializer.Deserialize<QrTokenPayload>(jsonBytes, JsonOptions);
        }
        catch (Exception)
        {
            throw new DomainException("Invalid QR token payload.");
        }

        if (payload is null ||
            payload.EnrollmentId == Guid.Empty ||
            payload.StudentId == Guid.Empty ||
            payload.SectionId == Guid.Empty ||
            payload.Exp <= 0)
        {
            throw new DomainException("Invalid QR token payload.");
        }

        var nowUnix = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        if (payload.Exp <= nowUnix)
            throw new DomainException("QR token has expired.");

        return payload;
    }

    private byte[] GetValidatedKey()
    {
        if (string.IsNullOrWhiteSpace(_settings.Secret) || Encoding.UTF8.GetByteCount(_settings.Secret) < 32)
            throw new InvalidOperationException("QrSettings:Secret must be configured with at least 32 bytes.");

        return Encoding.UTF8.GetBytes(_settings.Secret);
    }

    private static byte[] ComputeHmac(byte[] keyBytes, string encodedPayload)
        => HMACSHA256.HashData(keyBytes, Encoding.UTF8.GetBytes(encodedPayload));

    private static string Base64UrlEncode(byte[] data)
        => Convert.ToBase64String(data)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

    private static byte[] Base64UrlDecode(string input)
    {
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
            case 1: throw new FormatException("Invalid Base64Url length.");
        }

        return Convert.FromBase64String(padded);
    }
}
