using System.Security.Claims;
using AssetFlow.Domain.Enums;

namespace AssetFlow.Application.Abstractions;

/// <summary>
/// Resolves the current request's authenticated user. Backed by the
/// JWT bearer middleware in <c>Program.cs</c> via
/// <c>Infrastructure.Identity.CurrentUserService</c>.
///
/// Hard requirement (P1.5): every handler that calls
/// <see cref="RequireUserId"/> runs after the <c>[Authorize]</c>
/// attribute has populated <see cref="HttpContext.User"/>. Anonymous
/// callers are rejected with <see cref="UnauthorizedAccessException"/>
/// (mapped to 403 by the global exception middleware — note that
/// <c>[Authorize]</c> returns 401 before the handler runs; this
/// exception is the belt-and-braces fallback if the attribute is
/// ever forgotten).
/// </summary>
public interface IUserContext
{
    /// <summary>True when the request carries an authenticated principal.</summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// The <c>ClaimTypes.NameIdentifier</c> value of the current
    /// principal, or <c>null</c> when anonymous. Use
    /// <see cref="RequireUserId"/> in handlers that mandate a user id.
    /// </summary>
    string? UserId { get; }

    /// <summary>The roles attached to the current principal.</summary>
    IReadOnlyCollection<UserRole> Roles { get; }

    /// <summary>
    /// Throw <see cref="UnauthorizedAccessException"/> if no user is
    /// signed in; return the user id otherwise. Idempotent on
    /// repeated calls within the same request.
    /// </summary>
    string RequireUserId();
}