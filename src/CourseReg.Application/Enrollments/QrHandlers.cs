using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;

namespace CourseReg.Application.Enrollments;

public record QrTokenPayload(Guid EnrollmentId, Guid StudentId, Guid SectionId, long Exp);

public record GeneratedQrToken(string Token, DateTime ExpiresAt);

public interface IQrTokenService
{
    GeneratedQrToken GenerateToken(Guid enrollmentId, Guid studentId, Guid sectionId);
    QrTokenPayload ValidateToken(string token);
}

public record GetEnrollmentQrQuery(Guid EnrollmentId, Guid RequestingUserId, bool IsAdmin);

public record EnrollmentQrDto(
    Guid EnrollmentId,
    Guid StudentId,
    Guid CourseSectionId,
    string Token,
    DateTime ExpiresAt);

public record VerifyEnrollmentQrCommand(string Token);

public record VerifiedEnrollmentQrDto(
    Guid EnrollmentId,
    Guid StudentId,
    Guid CourseSectionId,
    string SectionCode,
    string CourseCode,
    string CourseName,
    EnrollmentStatus Status,
    DateTime CreatedAt,
    DateTime ExpiresAt);

public class GetEnrollmentQrQueryHandler(
    IEnrollmentRepository repository,
    IQrTokenService qrTokenService)
{
    public async Task<EnrollmentQrDto> HandleAsync(GetEnrollmentQrQuery query, CancellationToken ct = default)
    {
        var enrollment = await repository.GetByIdAsync(query.EnrollmentId, ct)
            ?? throw new KeyNotFoundException($"Enrollment '{query.EnrollmentId}' was not found.");

        if (!query.IsAdmin && enrollment.StudentId != query.RequestingUserId)
            throw new ForbiddenException("The student can only generate a QR code for their own enrollment.");

        if (enrollment.Status != EnrollmentStatus.Registered)
            throw new DomainException("QR code can only be generated for an active registered enrollment.");

        var generated = qrTokenService.GenerateToken(enrollment.Id, enrollment.StudentId, enrollment.CourseSectionId);
        return new EnrollmentQrDto(
            enrollment.Id,
            enrollment.StudentId,
            enrollment.CourseSectionId,
            generated.Token,
            generated.ExpiresAt);
    }
}

public class VerifyEnrollmentQrCommandHandler(
    IEnrollmentRepository repository,
    IQrTokenService qrTokenService)
{
    public async Task<VerifiedEnrollmentQrDto> HandleAsync(VerifyEnrollmentQrCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.Token))
            throw new DomainException("QR token is required.");

        var payload = qrTokenService.ValidateToken(command.Token);

        var enrollment = await repository.GetByIdAsync(payload.EnrollmentId, ct)
            ?? throw new DomainException("Enrollment for this QR token was not found.");

        if (enrollment.StudentId != payload.StudentId || enrollment.CourseSectionId != payload.SectionId)
            throw new DomainException("QR token does not match the enrollment record.");

        if (enrollment.Status == EnrollmentStatus.Cancelled)
            throw new DomainException("Enrollment has been cancelled.");

        if (enrollment.Status != EnrollmentStatus.Registered)
            throw new DomainException("Enrollment is not in Registered status.");

        var section = await repository.GetSectionAsync(enrollment.CourseSectionId, ct)
            ?? throw new DomainException("Course section for this enrollment was not found.");
        var course = await repository.GetCourseAsync(section.CourseId, ct)
            ?? throw new DomainException("Course for this enrollment was not found.");

        var expiresAt = DateTimeOffset.FromUnixTimeSeconds(payload.Exp).UtcDateTime;
        return new VerifiedEnrollmentQrDto(
            enrollment.Id,
            enrollment.StudentId,
            enrollment.CourseSectionId,
            section.Code,
            course.Code,
            course.Name,
            enrollment.Status,
            enrollment.CreatedAt,
            expiresAt);
    }
}
