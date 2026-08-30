using System.Security.Claims;
using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace AssetFlow.Infrastructure.Identity;

/// <summary>
/// Production <see cref="IUserContext"/>. Resolves the current user +
/// roles from <see cref="HttpContext.User"/> — populated by the JWT
/// bearer middleware (P1.3) from the validated token's claims.
/// </summary>
public class CurrentUserService : IUserContext
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(IHttpContextAccessor accessor) => _accessor = accessor;

    private ClaimsPrincipal? Principal => _accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public string? UserId => Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

    public IReadOnlyCollection<UserRole> Roles
    {
        get
        {
            if (Principal is null) return Array.Empty<UserRole>();
            return Principal.FindAll(ClaimTypes.Role)
                .Select(c => Enum.TryParse<UserRole>(c.Value, out var role) ? role : (UserRole?)null)
                .Where(r => r.HasValue)
                .Select(r => r!.Value)
                .ToArray();
        }
    }

    public string RequireUserId()
    {
        var id = UserId;
        if (string.IsNullOrEmpty(id))
            throw new UnauthorizedAccessException(
                "User id is required for this operation but no authenticated principal is present.");
        return id;
    }
}