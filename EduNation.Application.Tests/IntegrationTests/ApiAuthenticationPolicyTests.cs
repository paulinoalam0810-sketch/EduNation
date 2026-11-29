using System.Net;
using System.Text;
using EduNation.Application.Tests.Infrastructure;

namespace EduNation.Application.Tests.Integration;

public sealed class ApiAuthenticationPolicyTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ApiAuthenticationPolicyTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        _client.DefaultRequestHeaders.Authorization = null;
    }

    [Theory]
    [InlineData("/api/students")]
    [InlineData("/api/teachers")]
    [InlineData("/api/courses")]
    [InlineData("/api/academic-periods")]
    [InlineData("/api/enrollments")]
    [InlineData("/api/grades")]
    [InlineData("/api/institutions")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/auth/institutions")]
    public async Task ProtectedEndpoints_ShouldRejectAnonymousRequests(string endpoint)
    {
        using var response = await _client.GetAsync(endpoint);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/switch-institution")]
    public async Task ProtectedPostEndpoints_ShouldRejectAnonymousRequests(string endpoint)
    {
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(endpoint, content);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ApiResponses_ShouldIncludeSecurityHeaders()
    {
        using var response = await _client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal(
            "camera=(), geolocation=(), microphone=()",
            response.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public async Task Logout_ShouldRequireSameSiteWebClientHeader()
    {
        using var content = new StringContent("{}", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync("/api/auth/logout", content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/register")]
    [InlineData("/api/auth/login")]
    public async Task PublicAuthenticationEndpoints_ShouldBeReachableWithoutAuthentication(string endpoint)
    {
        using var content = new StringContent("{", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(endpoint, content);

        var expected = endpoint.EndsWith("/register", StringComparison.Ordinal)
            ? HttpStatusCode.Gone
            : HttpStatusCode.BadRequest;
        Assert.Equal(expected, response.StatusCode);
    }
}
