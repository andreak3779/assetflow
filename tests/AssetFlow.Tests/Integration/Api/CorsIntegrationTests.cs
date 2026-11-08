using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace AssetFlow.Tests.Integration.Api;

/// <summary>
/// P3.7 — CORS coverage for the Angular dev server.
///
/// The browser enforces CORS before the request reaches the server, so a
/// missing CORS policy looks exactly like a broken endpoint from the
/// UI's point of view. These tests assert both halves of the contract:
///
///   1. The preflight (OPTIONS + Origin + Access-Control-Request-Method)
///      is answered with the right allow-origin header and does NOT get
///      rejected by the [Authorize] filter. A preflight carries no
///      credentials by design, so it must not be challenged.
///   2. The actual request carries the allow-origin header back.
///   3. A disallowed origin does not receive the allow-origin header.
///
/// The policy name and allowed origins come from configuration
/// ("Cors:AllowedOrigins"), so these tests override configuration rather
/// than hardcoding the dev origin.
/// </summary>
public class CorsIntegrationTests : IClassFixture<CorsIntegrationTests.CorsTestFactory>
{
    private const string AllowedOrigin = "http://localhost:4200";
    private const string DisallowedOrigin = "http://evil.example.com";

    private readonly CorsTestFactory _factory;

    public CorsIntegrationTests(CorsTestFactory factory) => _factory = factory;

    /// <summary>
    /// A factory that pins the CORS allowed-origins list so the test
    /// doesn't depend on whatever the committed appsettings.json says.
    ///
    /// Derives from <see cref="AssetFlowApiFactory"/> so it inherits the
    /// Cosmos-or-SQLite provider fallback — without that, the host tries
    /// to reach the emulator on startup and fails.
    /// </summary>
    public sealed class CorsTestFactory : AssetFlowApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Cors:AllowedOrigins:0"] = AllowedOrigin,
                });
            });
        }
    }

    [Fact]
    public async Task Preflight_FromAllowedOrigin_ShouldReturnAllowOriginHeader()
    {
        var client = _factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Options, "/api/assets");
        request.Headers.Add("Origin", AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin")
            .Should().ContainSingle()
            .Which.Should().Be(AllowedOrigin);
    }

    [Fact]
    public async Task Preflight_ShouldNotBeRejectedByAuthorization()
    {
        // Regression guard for the middleware ordering: CORS must run
        // BEFORE UseAuthentication/UseAuthorization. If the order ever
        // flips, the preflight gets a 401 (from [Authorize]) instead of
        // the 204 + allow-origin header, and every browser call breaks
        // with a misleading "CORS error".
        var client = _factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Options, "/api/dashboard/summary");
        request.Headers.Add("Origin", AllowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ActualRequest_FromAllowedOrigin_ShouldReturnAllowOriginHeader()
    {
        var client = _factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/categories");
        request.Headers.Add("Origin", AllowedOrigin);

        var response = await client.SendAsync(request);

        // The endpoint itself is [Authorize]-protected, so an anonymous
        // call is a 401 — but the CORS headers must still be present so
        // the browser can read the response body (including the
        // ProblemDetails) rather than reporting a generic CORS failure.
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.GetValues("Access-Control-Allow-Origin")
            .Should().ContainSingle()
            .Which.Should().Be(AllowedOrigin);
    }

    [Fact]
    public async Task Preflight_FromDisallowedOrigin_ShouldNotReturnAllowOriginHeader()
    {
        var client = _factory.CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Options, "/api/assets");
        request.Headers.Add("Origin", DisallowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin")
            .Should().BeFalse("only configured origins may be echoed back");
    }
}
