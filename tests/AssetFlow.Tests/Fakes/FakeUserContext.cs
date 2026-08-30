using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Enums;

namespace AssetFlow.Tests.Fakes;

/// <summary>
/// Hand-written <see cref="IUserContext"/> for handler tests. Default
/// state is an authenticated Admin with the conventional "user-1" id —
/// the same identity the test pipeline used before P1.5, so existing
/// test assertions (e.g. <c>assignment.AssignedByUserId == "user-1"</c>)
/// keep working. Tests that need anonymous behaviour or specific roles
/// set the properties on the instance.
/// </summary>
public class FakeUserContext : IUserContext
{
    /// <summary>Default user id used by every handler test unless overridden.</summary>
    public const string DefaultUserId = "user-1";

    /// <summary>Default role set used by every handler test unless overridden.</summary>
    public static readonly IReadOnlyCollection<UserRole> DefaultRoles =
        new[] { UserRole.Admin };

    public FakeUserContext()
    {
        UserId = DefaultUserId;
        Roles = DefaultRoles;
    }

    /// <summary>Set to <c>null</c> to simulate an anonymous request.</summary>
    public string? UserId { get; set; }

    public IReadOnlyCollection<UserRole> Roles { get; set; }

    public bool IsAuthenticated => !string.IsNullOrEmpty(UserId);

    public string RequireUserId()
    {
        if (string.IsNullOrEmpty(UserId))
            throw new UnauthorizedAccessException(
                "User id is required for this operation but no authenticated principal is present.");
        return UserId;
    }
}