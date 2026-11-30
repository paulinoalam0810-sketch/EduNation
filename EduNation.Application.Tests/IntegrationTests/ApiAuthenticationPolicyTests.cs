using System.Net;
using System.Text;
using EduNation.Application.Tests.Infrastructure;

namespace EduNation.Application.Tests.Integration;

public sealed class ApiAuthenticationPolicyTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ApiAuthenticationPolicyTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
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
        Assert.Equal("default-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("none", response.Headers.GetValues("X-Permitted-Cross-Domain-Policies").Single());
        Assert.Equal(
            "camera=(), geolocation=(), microphone=()",
            response.Headers.GetValues("Permissions-Policy").Single());
        Assert.Equal("no-store, no-cache, max-age=0", response.Headers.GetValues("Cache-Control").Single());
        Assert.Equal("no-cache", response.Headers.GetValues("Pragma").Single());
        Assert.Equal(DateTimeOffset.UnixEpoch, response.Content.Headers.Expires);
    }

    [Fact]
    public async Task ApiResponses_ShouldNotBeCached()
    {
        using var response = await _client.GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("no-store", response.Headers.GetValues("Cache-Control").Single());
    }
    [Fact]
    public async Task Hsts_ShouldBeIncludedForHttpsRequestsOutsideDevelopment()
    {
        using var httpsClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://edunation.test")
        });

        using var response = await httpsClient.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("max-age=31536000", response.Headers.GetValues("Strict-Transport-Security").Single());
        Assert.Contains("includeSubDomains", response.Headers.GetValues("Strict-Transport-Security").Single());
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

    [Fact]
    public async Task DocumentUploads_ShouldBeRateLimitedBeforeAuthorization()
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var content = new MultipartFormDataContent();
            using var response = await _client.PostAsync("/api/documents", content);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var limitedContent = new MultipartFormDataContent();
        using var limitedResponse = await _client.PostAsync("/api/documents", limitedContent);
        Assert.Equal(HttpStatusCode.TooManyRequests, limitedResponse.StatusCode);
    }

    [Fact]
    public async Task PrivacyDataExports_ShouldBeRateLimitedBeforeAuthorization()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var response = await _client.GetAsync("/api/privacy/export");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var limitedResponse = await _client.GetAsync("/api/privacy/export");
        Assert.Equal(HttpStatusCode.TooManyRequests, limitedResponse.StatusCode);
    }
}
