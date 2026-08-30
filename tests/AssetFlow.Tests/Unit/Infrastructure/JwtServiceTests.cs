using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AssetFlow.Application.Abstractions;
using AssetFlow.Domain.Enums;
using AssetFlow.Infrastructure.Identity;
using AssetFlow.Tests.Fakes;
using FluentAssertions;

namespace AssetFlow.Tests.Unit.Infrastructure;

/// <summary>
/// P1.2: contract tests for <see cref="JwtService"/>. The
/// implementation is the production class — no mocking — because the
/// whole point of these tests is to pin the wire format
/// (claim names, issuer, audience, signature, lifetimes).
/// </summary>
public class JwtServiceTests
{
    private const string TestKey = "test-signing-key-must-be-at-least-32-bytes-for-hs256!!";
    private const string TestIssuer = "assetflow-tests";
    private const string TestAudience = "assetflow-test-client";

    private static JwtService CreateService(FakeDateTimeProvider clock) =>
        new(new JwtSettings
        {
            Issuer = TestIssuer,
            Audience = TestAudience,
            SigningKey = TestKey,
            AccessTokenLifetime = TimeSpan.FromMinutes(15),
            RefreshTokenLifetime = TimeSpan.FromDays(7),
        }, clock);

    // --- Construction guards ------------------------------------------

    [Fact]
    public void Ctor_WithShortSigningKey_ShouldThrow()
    {
        Action act = () => _ = new JwtService(new JwtSettings
        {
            Issuer = TestIssuer,
            Audience = TestAudience,
            SigningKey = "too-short",
        }, new FakeDateTimeProvider());

        act.Should().Throw<ArgumentException>()
            .WithMessage("*at least 32 characters*");
    }

    [Fact]
    public void Ctor_WithEmptyIssuer_ShouldThrow()
    {
        Action act = () => _ = new JwtService(new JwtSettings
        {
            Issuer = "",
            Audience = TestAudience,
            SigningKey = TestKey,
        }, new FakeDateTimeProvider());

        act.Should().Throw<ArgumentException>().WithMessage("*Issuer*");
    }

    [Fact]
    public void Ctor_WithEmptyAudience_ShouldThrow()
    {
        Action act = () => _ = new JwtService(new JwtSettings
        {
            Issuer = TestIssuer,
            Audience = "",
            SigningKey = TestKey,
        }, new FakeDateTimeProvider());

        act.Should().Throw<ArgumentException>().WithMessage("*Audience*");
    }

    // --- Issue --------------------------------------------------------

    [Fact]
    public void IssueAccessToken_ShouldReturnNonEmptyJwt_WithExpectedLifetime()
    {
        var clock = new FakeDateTimeProvider();
        var sut = CreateService(clock);

        var issued = sut.IssueAccessToken("user-123", new[] { UserRole.Admin });

        issued.Token.Should().NotBeNullOrEmpty();
        // Three base64url segments separated by dots.
        issued.Token.Split('.').Should().HaveCount(3);
        issued.ExpiresAt.Should().Be(clock.UtcNow + TimeSpan.FromMinutes(15));
    }

    [Fact]
    public void IssueAccessToken_ShouldEmbedSubAndRolesClaims()
    {
        var sut = CreateService(new FakeDateTimeProvider());

        var issued = sut.IssueAccessToken("user-abc", new[] { UserRole.Admin, UserRole.Manager });

        // Read without validating signatures so we can inspect raw claims.
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(issued.Token);
        jwt.Subject.Should().Be("user-abc");
        jwt.Issuer.Should().Be(TestIssuer);
        jwt.Audiences.Should().Contain(TestAudience);

        var roles = jwt.Claims.Where(c => c.Type == ClaimTypes.Role).Select(c => c.Value).ToList();
        roles.Should().Contain(new[] { "Admin", "Manager" });
    }

    [Fact]
    public void IssueAccessToken_WithEmptyUserId_ShouldThrow()
    {
        var sut = CreateService(new FakeDateTimeProvider());
        Action act = () => _ = sut.IssueAccessToken("", new[] { UserRole.Admin });
        act.Should().Throw<ArgumentException>();
    }

    // --- Round-trip ---------------------------------------------------

    [Fact]
    public void ValidateAccessToken_WithFreshToken_ShouldReturnPrincipalWithUserIdAndRoles()
    {
        var sut = CreateService(new FakeDateTimeProvider());
        var issued = sut.IssueAccessToken("user-xyz", new[] { UserRole.Admin, UserRole.Employee });

        var principal = sut.ValidateAccessToken(issued.Token);

        principal.Should().NotBeNull();
        principal.FindFirst(ClaimTypes.NameIdentifier)!.Value.Should().Be("user-xyz");
        principal.FindAll(ClaimTypes.Role).Select(c => c.Value)
            .Should().Contain(new[] { "Admin", "Employee" });
        principal.IsInRole("Admin").Should().BeTrue();
        principal.IsInRole("Manager").Should().BeFalse();
    }

    [Fact]
    public void ValidateAccessToken_WithTokenSignedByDifferentKey_ShouldThrow()
    {
        var clock = new FakeDateTimeProvider();
        var signer = CreateService(clock);
        var verifier = new JwtService(new JwtSettings
        {
            Issuer = TestIssuer,
            Audience = TestAudience,
            SigningKey = "a-completely-different-key-of-sufficient-length-32+",
        }, clock);

        var issued = signer.IssueAccessToken("user-1", new[] { UserRole.Admin });

        Action act = () => _ = verifier.ValidateAccessToken(issued.Token);
        act.Should().Throw<InvalidJwtException>();
    }

    [Fact]
    public void ValidateAccessToken_WithExpiredToken_ShouldThrowInvalidJwt()
    {
        var clock = new FakeDateTimeProvider();
        var sut = CreateService(clock);

        // Issue at clock time, then advance past the lifetime + the
        // configured ClockSkew window (1 minute). A token issued at
        // 09:00 with a 15-minute lifetime is considered expired at
        // 09:17 (1 minute past 09:15).
        var issued = sut.IssueAccessToken("user-1", new[] { UserRole.Admin });
        clock.AdvanceBy(TimeSpan.FromMinutes(17));

        Action act = () => _ = sut.ValidateAccessToken(issued.Token);
        act.Should().Throw<InvalidJwtException>()
            .WithMessage("*expired*");
    }

    [Fact]
    public void ValidateAccessToken_WithMalformedToken_ShouldThrow()
    {
        var sut = CreateService(new FakeDateTimeProvider());
        Action act = () => _ = sut.ValidateAccessToken("not-a-jwt");
        act.Should().Throw<InvalidJwtException>();
    }

    [Fact]
    public void ValidateAccessToken_WithEmptyToken_ShouldThrow()
    {
        var sut = CreateService(new FakeDateTimeProvider());
        Action act = () => _ = sut.ValidateAccessToken("");
        act.Should().Throw<ArgumentException>();
    }

    // --- Refresh token ------------------------------------------------

    [Fact]
    public void GenerateRefreshToken_ShouldReturnBase64UrlEncodedString()
    {
        var sut = CreateService(new FakeDateTimeProvider());
        var token = sut.GenerateRefreshToken();

        token.Should().NotBeNullOrEmpty();
        // base64url: A-Z a-z 0-9 - _  (no padding '=').
        token.Should().MatchRegex(@"^[A-Za-z0-9\-_]+$");
    }

    [Fact]
    public void GenerateRefreshToken_CalledTwice_ShouldReturnDistinctTokens()
    {
        var sut = CreateService(new FakeDateTimeProvider());
        var t1 = sut.GenerateRefreshToken();
        var t2 = sut.GenerateRefreshToken();
        t1.Should().NotBe(t2);
    }
}