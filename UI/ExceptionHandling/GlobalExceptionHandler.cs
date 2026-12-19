using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using eventsynс.Domain;
using eventsynс.Startup;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace eventsynс.UI.ExceptionHandling;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var analytics = context.Request.Path.StartsWithSegments("/api/analytics");
        var (statusCode, title, detail, code) = exception switch
        {
            PostgresException { SqlState: PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.UndefinedColumn }
                when analytics => (
                    StatusCodes.Status503ServiceUnavailable,
                    "Analytics unavailable",
                    "The analytics database schema is incomplete.",
                    "analytics_schema_missing"),
            PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege } when analytics => (
                StatusCodes.Status503ServiceUnavailable,
                "Analytics unavailable",
                "The analytics storage permissions are incomplete.",
                "analytics_db_permission"),
            NpgsqlException when analytics => (
                StatusCodes.Status503ServiceUnavailable,
                "Analytics unavailable",
                "The analytics database did not complete the request.",
                "analytics_db_error"),
            BadHttpRequestException badRequest => (
                badRequest.StatusCode,
                "Bad request",
                badRequest.Message,
                "bad_request"),
            NotImplementedException => (
                StatusCodes.Status501NotImplemented,
                "Not implemented",
                "This operation is not implemented.",
                "not_implemented"),
            NotSupportedException => (
                StatusCodes.Status501NotImplemented,
                "Not implemented",
                "This operation is not supported.",
                "not_supported"),
            TaskCanceledException or TimeoutException => (
                StatusCodes.Status504GatewayTimeout,
                "Gateway timeout",
                "The operation timed out.",
                "gateway_timeout"),
            HttpRequestException => (
                StatusCodes.Status502BadGateway,
                "Bad gateway",
                "A dependent service returned an error.",
                "bad_gateway"),
            AggregateException aggregate
                when aggregate.InnerExceptions.Any(error =>
                    error is HttpRequestException or TaskCanceledException or TimeoutException) => (
                        StatusCodes.Status502BadGateway,
                        "Bad gateway",
                        "One or more dependent service requests failed.",
                        "bad_gateway"),
            ArgumentOutOfRangeException argumentOutOfRange => (
                StatusCodes.Status400BadRequest,
                "Invalid argument",
                string.IsNullOrWhiteSpace(argumentOutOfRange.Message)
                    ? "One or more argument values are invalid."
                    : argumentOutOfRange.Message,
                "invalid_argument"),
            InvalidCredentialException => (
                StatusCodes.Status401Unauthorized,
                "Authentication failed",
                "The provided credentials are invalid.",
                "invalid_credentials"),
            UnauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "Forbidden",
                "You do not have permission to perform this operation.",
                "forbidden"),
            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource not found",
                "The requested resource was not found.",
                "resource_not_found"),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Concurrency conflict",
                "The resource was modified by another request.",
                "concurrency_conflict"),
            InvalidOperationException invalidOperation
                when DomainConflict.IsConflict(invalidOperation) => (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    string.IsNullOrWhiteSpace(invalidOperation.Message)
                        ? "The operation conflicts with the current resource state."
                        : invalidOperation.Message,
                    "domain_conflict"),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal server error",
                "An unexpected error occurred.",
                "internal_error")
        };

        if (statusCode >= 500)
        {
            logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning("Request failed with {StatusCode} for {Method} {Path}: {Error}",
                statusCode, context.Request.Method, context.Request.Path, detail);
        }

        context.Response.StatusCode = statusCode;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Type = $"https://eventsync/errors/{code}",
            Instance = context.Request.Path
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        if (analytics && statusCode >= 500 && VerifiedDeploymentProbe(context))
        {
            var migration = context.RequestServices.GetRequiredService<AnalyticsMigrationState>();
            var postgres = exception as PostgresException;
            problem.Extensions["diagnostics"] = new
            {
                migrationPhase = migration.Phase,
                migrationFailure = migration.Failure,
                databaseCode = postgres?.SqlState,
                missingObject = postgres?.SqlState is PostgresErrorCodes.UndefinedTable or PostgresErrorCodes.UndefinedColumn
                    ? postgres.MessageText : null
            };
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static bool VerifiedDeploymentProbe(HttpContext context)
    {
        var expected = context.RequestServices.GetRequiredService<IConfiguration>()["Analytics:DeploymentProbeKey"];
        return !string.IsNullOrEmpty(expected)
            && context.Request.Headers["X-Analytics-Deployment-Probe"] is [string provided]
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(provided));
    }
}
