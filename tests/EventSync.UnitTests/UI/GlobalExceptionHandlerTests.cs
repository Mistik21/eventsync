using System.Security.Authentication;
using eventsynс.UI.ExceptionHandling;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EventSync.UnitTests.UI;

public class GlobalExceptionHandlerTests
{
    [Theory]
    [MemberData(nameof(ExpectedProblemDetails))]
    public async Task TryHandleAsync_ReturnsMappedProblemDetails(
        Exception exception,
        int expectedStatus,
        string expectedTitle,
        string expectedCode)
    {
        var context = CreateHttpContext();
        var problemDetailsService = new CapturingProblemDetailsService();
        var handler = new GlobalExceptionHandler(
            NullLogger<GlobalExceptionHandler>.Instance,
            problemDetailsService);

        var handled = await handler.TryHandleAsync(context, exception, CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(expectedStatus, context.Response.StatusCode);
        Assert.NotNull(problemDetailsService.Context);
        Assert.Equal(expectedStatus, problemDetailsService.Context.ProblemDetails.Status);
        Assert.Equal(expectedTitle, problemDetailsService.Context.ProblemDetails.Title);
        Assert.Equal("/api/test", problemDetailsService.Context.ProblemDetails.Instance);
        Assert.Equal(expectedCode, problemDetailsService.Context.ProblemDetails.Extensions["code"]);
        Assert.Equal(context.TraceIdentifier,
            problemDetailsService.Context.ProblemDetails.Extensions["traceId"]);
        Assert.Same(exception, problemDetailsService.Context.Exception);
    }

    [Fact]
    public async Task TryHandleAsync_LogsServerErrorAsError()
    {
        var logger = new CapturingLogger<GlobalExceptionHandler>();
        var context = CreateHttpContext();
        var handler = new GlobalExceptionHandler(
            logger,
            new CapturingProblemDetailsService());

        await handler.TryHandleAsync(
            context,
            new InvalidOperationException("Database unavailable"),
            CancellationToken.None);

        Assert.Contains(logger.Entries,
            entry => entry.Level == LogLevel.Error &&
                     entry.Exception is InvalidOperationException);
    }

    [Fact]
    public async Task TryHandleAsync_LogsClientErrorAsWarning()
    {
        var logger = new CapturingLogger<GlobalExceptionHandler>();
        var context = CreateHttpContext();
        var handler = new GlobalExceptionHandler(
            logger,
            new CapturingProblemDetailsService());

        await handler.TryHandleAsync(
            context,
            new UnauthorizedAccessException(),
            CancellationToken.None);

        Assert.Contains(logger.Entries,
            entry => entry.Level == LogLevel.Warning);
    }

    public static IEnumerable<object[]> ExpectedProblemDetails()
    {
        yield return
        [
            new BadHttpRequestException("Malformed request", StatusCodes.Status400BadRequest),
            StatusCodes.Status400BadRequest,
            "Bad request",
            "bad_request"
        ];
        yield return
        [
            new ArgumentOutOfRangeException("budget"),
            StatusCodes.Status400BadRequest,
            "Invalid argument",
            "invalid_argument"
        ];
        yield return
        [
            new InvalidCredentialException(),
            StatusCodes.Status401Unauthorized,
            "Authentication failed",
            "invalid_credentials"
        ];
        yield return
        [
            new UnauthorizedAccessException(),
            StatusCodes.Status403Forbidden,
            "Forbidden",
            "forbidden"
        ];
        yield return
        [
            new KeyNotFoundException(),
            StatusCodes.Status404NotFound,
            "Resource not found",
            "resource_not_found"
        ];
        yield return
        [
            new DbUpdateConcurrencyException(),
            StatusCodes.Status409Conflict,
            "Concurrency conflict",
            "concurrency_conflict"
        ];
        yield return
        [
            new NotImplementedException(),
            StatusCodes.Status501NotImplemented,
            "Not implemented",
            "not_implemented"
        ];
        yield return
        [
            new HttpRequestException(),
            StatusCodes.Status502BadGateway,
            "Bad gateway",
            "bad_gateway"
        ];
        yield return
        [
            new TaskCanceledException(),
            StatusCodes.Status504GatewayTimeout,
            "Gateway timeout",
            "gateway_timeout"
        ];
        yield return
        [
            new AggregateException(new HttpRequestException()),
            StatusCodes.Status502BadGateway,
            "Bad gateway",
            "bad_gateway"
        ];
        yield return
        [
            CreateDomainConflict(),
            StatusCodes.Status409Conflict,
            "Conflict",
            "domain_conflict"
        ];
        yield return
        [
            new InvalidOperationException("Unexpected"),
            StatusCodes.Status500InternalServerError,
            "Internal server error",
            "internal_error"
        ];
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/test";
        context.TraceIdentifier = "test-trace-id";
        return context;
    }

    private static InvalidOperationException CreateDomainConflict()
    {
        var exception = new InvalidOperationException();
        exception.Data["EventSync.DomainConflict"] = true;
        return exception;
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public ProblemDetailsContext? Context { get; private set; }

        public bool TryWrite(ProblemDetailsContext context)
        {
            Context = context;
            return true;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            Context = context;
            return ValueTask.FromResult(true);
        }

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            Context = context;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, exception));
        }
    }

    private sealed record LogEntry(LogLevel Level, Exception? Exception);
}
