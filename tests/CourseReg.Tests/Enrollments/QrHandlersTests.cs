using CourseReg.Application.Enrollments;
using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;
using CourseReg.Domain.Repositories;
using FluentAssertions;
using Moq;

namespace CourseReg.Tests.Enrollments;

public class QrHandlersTests
{
    private readonly Mock<IEnrollmentRepository> _repository = new();
    private readonly Mock<IQrTokenService> _qrService = new();

    [Fact]
    public async Task GetQr_OwnerStudent_ReturnsQrDto()
    {
        var studentId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var enrollment = Enrollment.Create(studentId, sectionId, DateTime.UtcNow);
        var expiresAt = DateTime.UtcNow.AddMinutes(15);

        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);
        _qrService.Setup(x => x.GenerateToken(enrollment.Id, studentId, sectionId))
            .Returns(new GeneratedQrToken("signed.qr.token", expiresAt));

        var handler = new GetEnrollmentQrQueryHandler(_repository.Object, _qrService.Object);
        var result = await handler.HandleAsync(new GetEnrollmentQrQuery(enrollment.Id, studentId, IsAdmin: false));

        result.EnrollmentId.Should().Be(enrollment.Id);
        result.Token.Should().Be("signed.qr.token");
        result.ExpiresAt.Should().Be(expiresAt);
    }

    [Fact]
    public async Task GetQr_DifferentStudent_ThrowsForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var enrollment = Enrollment.Create(ownerId, Guid.NewGuid(), DateTime.UtcNow);

        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        var handler = new GetEnrollmentQrQueryHandler(_repository.Object, _qrService.Object);

        await FluentActions.Invoking(() =>
                handler.HandleAsync(new GetEnrollmentQrQuery(enrollment.Id, otherId, IsAdmin: false)))
            .Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task GetQr_CancelledEnrollment_ThrowsDomainException()
    {
        var studentId = Guid.NewGuid();
        var enrollment = Enrollment.Create(studentId, Guid.NewGuid(), DateTime.UtcNow);
        enrollment.Cancel(DateTime.UtcNow);

        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);

        var handler = new GetEnrollmentQrQueryHandler(_repository.Object, _qrService.Object);

        await FluentActions.Invoking(() =>
                handler.HandleAsync(new GetEnrollmentQrQuery(enrollment.Id, studentId, IsAdmin: false)))
            .Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task VerifyQr_ValidActiveEnrollment_ReturnsVerifiedDetails()
    {
        var studentId = Guid.NewGuid();
        var course = Course.Create("CS101", "Intro to CS", 3);
        var period = RegistrationPeriod.Create("HK1", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
        var section = CourseSection.Create(course.Id, period.Id, "CS101-01", "Dr. Nguyen", 30);
        var enrollment = Enrollment.Create(studentId, section.Id, DateTime.UtcNow);
        var exp = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds();

        _qrService.Setup(x => x.ValidateToken("valid-token"))
            .Returns(new QrTokenPayload(enrollment.Id, studentId, section.Id, exp));
        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);
        _repository.Setup(x => x.GetSectionAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
        _repository.Setup(x => x.GetCourseAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);

        var handler = new VerifyEnrollmentQrCommandHandler(_repository.Object, _qrService.Object);
        var result = await handler.HandleAsync(new VerifyEnrollmentQrCommand("valid-token"));

        result.EnrollmentId.Should().Be(enrollment.Id);
        result.CourseCode.Should().Be("CS101");
        result.SectionCode.Should().Be("CS101-01");
        result.Status.Should().Be(EnrollmentStatus.Registered);
    }

    [Fact]
    public async Task VerifyQr_CancelledEnrollment_ThrowsDomainException()
    {
        var studentId = Guid.NewGuid();
        var sectionId = Guid.NewGuid();
        var enrollment = Enrollment.Create(studentId, sectionId, DateTime.UtcNow);
        enrollment.Cancel(DateTime.UtcNow);
        var exp = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds();

        _qrService.Setup(x => x.ValidateToken("token"))
            .Returns(new QrTokenPayload(enrollment.Id, studentId, sectionId, exp));
        _repository.Setup(x => x.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);

        var handler = new VerifyEnrollmentQrCommandHandler(_repository.Object, _qrService.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new VerifyEnrollmentQrCommand("token")))
            .Should().ThrowAsync<DomainException>()
            .WithMessage("*cancelled*");
    }

    [Fact]
    public async Task VerifyQr_InvalidSignatureOrExpiredFromService_PropagatesDomainException()
    {
        _qrService.Setup(x => x.ValidateToken("bad-token"))
            .Throws(new DomainException("Invalid QR token signature."));

        var handler = new VerifyEnrollmentQrCommandHandler(_repository.Object, _qrService.Object);

        await FluentActions.Invoking(() => handler.HandleAsync(new VerifyEnrollmentQrCommand("bad-token")))
            .Should().ThrowAsync<DomainException>();
    }
}
