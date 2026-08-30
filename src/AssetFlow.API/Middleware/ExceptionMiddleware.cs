using System.Net;
using System.Text.Json;
using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Exceptions;
using FluentValidation;

namespace AssetFlow.API.Middleware;

/// <summary>
/// Global exception-handling middleware. Sits first in the pipeline so every
/// unhandled exception in a downstream controller / handler is converted to
/// a JSON <see cref="ProblemDetails"/> response with the right HTTP status.
///
/// Mapping (per docs/AssetFlow_STATUS.md P0.2 + P1.x):
///   <see cref="ValidationException"/>     → 400 Bad Request   (with field errors)
///   <see cref="ArgumentException"/>       → 400 Bad Request
///   <see cref="KeyNotFoundException"/>    → 404 Not Found
///   <see cref="DomainException"/>         → 409 Conflict      (state-machine violations)
///   <see cref="UnauthorizedAccessException"/> → 403 Forbidden
///   <see cref="AuthenticationException"/> → 401 Unauthorized  (login / refresh)
///   <see cref="InvalidJwtException"/>     → 401 Unauthorized  (token validation)
///   <see cref="Exception"/>               → 500 Internal Server Error (log only, generic message)
///
/// P0 ships without auth, so the 403 path is dormant. P1 will start
/// throwing <see cref="UnauthorizedAccessException"/> from the auth filter.
/// </summary>
public class ExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.BadRequest,
                title: "Validation failed",
                detail: "One or more validation errors occurred.",
                extensions: new Dictionary<string, object?>
                {
                    ["errors"] = ex.Errors
                        .GroupBy(e => e.PropertyName)
                        .ToDictionary(
                            g => g.Key,
                            g => g.Select(e => e.ErrorMessage).ToArray())
                });
        }
        catch (ArgumentException ex)
        {
            // ThrowByDomain — domain factory argument validation (e.g. blank
            // Name, empty Guid) is a client error, not a server error.
            await WriteProblemAsync(
                context,
                HttpStatusCode.BadRequest,
                title: "Invalid argument",
                detail: ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.NotFound,
                title: "Resource not found",
                detail: ex.Message);
        }
        catch (DuplicateAssetTagException ex)
        {
            // Specialised 409 for the create-asset race (CreateAssetHandler
            // pre-checks uniqueness; if Cosmos still rejects, the handler
            // throws this typed exception). Maps the most common 500 to a
            // proper client error.
            await WriteProblemAsync(
                context,
                HttpStatusCode.Conflict,
                title: "Duplicate asset tag",
                detail: ex.Message);
        }
        catch (DomainException ex)
        {
            // All named domain transitions (AssetAlreadyAssigned,
            // InvalidStatusTransition, AssignmentAlreadyReturned, etc.)
            // derive from DomainException. 409 Conflict is the right code:
            // the request is well-formed but conflicts with the current
            // state of the resource.
            await WriteProblemAsync(
                context,
                HttpStatusCode.Conflict,
                title: "Domain rule violation",
                detail: ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.Forbidden,
                title: "Forbidden",
                detail: ex.Message);
        }
        catch (AuthenticationException ex)
        {
            // Thrown by LoginCommandHandler / RefreshTokenCommandHandler on
            // bad credentials. Do NOT leak which side failed (email vs
            // password) — the handler already returns a generic message.
            await WriteProblemAsync(
                context,
                HttpStatusCode.Unauthorized,
                title: "Unauthorized",
                detail: ex.Message);
        }
        catch (InvalidJwtException ex)
        {
            await WriteProblemAsync(
                context,
                HttpStatusCode.Unauthorized,
                title: "Invalid token",
                detail: ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception in request {Path}", context.Request.Path);

            // Don't leak internals — generic message in production. Include
            // the type name in Development so devs can spot a missing
            // catch clause.
            var detail = _env.IsDevelopment()
                ? $"{ex.GetType().Name}: {ex.Message}"
                : "An unexpected error occurred.";

            await WriteProblemAsync(
                context,
                HttpStatusCode.InternalServerError,
                title: "Server error",
                detail: detail);
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        HttpStatusCode status,
        string title,
        string detail,
        IDictionary<string, object?>? extensions = null)
    {
        // Don't try to write if the response has already started — that
        // would throw and mask the real error.
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/problem+json";

        var problem = new Dictionary<string, object?>
        {
            ["type"] = $"https://httpstatuses.io/{(int)status}",
            ["title"] = title,
            ["status"] = (int)status,
            ["detail"] = detail,
            ["instance"] = context.Request.Path.Value
        };

        if (extensions is not null)
        {
            foreach (var (k, v) in extensions)
                problem[k] = v;
        }

        await JsonSerializer.SerializeAsync(context.Response.Body, problem, JsonOptions);
    }
}
