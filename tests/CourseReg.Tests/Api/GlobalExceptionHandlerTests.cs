using System.Text.Json;
using CourseReg.API.Middleware;
using CourseReg.Domain.Exceptions;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace CourseReg.Tests.Api;

public class GlobalExceptionHandlerTests
{
    private readonly GlobalExceptionHandler _handler = new(NullLogger<GlobalExceptionHandler>.Instance);

    [Fact]
    public async Task DomainException_Returns400ProblemDetailsWithMessage()
    {
        var context = CreateContext("/api/enrollments");

        var handled = await _handler.TryHandleAsync(context, new DomainException("Schedule conflict detected."), CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        context.Response.ContentType.Should().Be("application/problem+json");
        var problem = await ReadProblemAsync(context);
        problem.Status.Should().Be(400);
        problem.Detail.Should().Be("Schedule conflict detected.");
    }

    [Fact]
    public async Task KeyNotFoundException_Returns404ProblemDetails()
    {
        var context = CreateContext("/api/courses/123");

        var handled = await _handler.TryHandleAsync(context, new KeyNotFoundException("Course not found."), CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        var problem = await ReadProblemAsync(context);
        problem.Status.Should().Be(404);
        problem.Detail.Should().Be("Course not found.");
    }

    [Fact]
    public async Task ForbiddenException_Returns403ProblemDetails()
    {
        var context = CreateContext("/api/enrollments/123");

        var handled = await _handler.TryHandleAsync(context, new ForbiddenException("Access denied."), CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        var problem = await ReadProblemAsync(context);
        problem.Status.Should().Be(403);
        problem.Detail.Should().Be("Access denied.");
    }

    [Fact]
    public async Task UnexpectedException_Returns500WithoutLeakingInternalMessage()
    {
        var context = CreateContext("/api/courses");

        var handled = await _handler.TryHandleAsync(context, new InvalidOperationException("Sensitive SQL connection string"), CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        var problem = await ReadProblemAsync(context);
        problem.Status.Should().Be(500);
        problem.Detail.Should().NotContain("Sensitive SQL connection string");
    }

    private static DefaultHttpContext CreateContext(string path) => new()
    {
        Request = { Path = path },
        Response = { Body = new MemoryStream() }
    };

    private static async Task<ProblemDetails> ReadProblemAsync(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return problem!;
    }
}
