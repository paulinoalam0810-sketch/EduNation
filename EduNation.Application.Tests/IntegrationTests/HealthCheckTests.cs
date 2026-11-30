using System.Net;
using EduNation.Application.Tests.Infrastructure;

namespace EduNation.Application.Tests.IntegrationTests;

public sealed class HealthCheckTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public HealthCheckTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task LivenessEndpoint_ShouldBeAnonymousAndHealthy()
    {
        using var client = _factory.CreateAnonymousClient();

        using var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ReadinessEndpoint_ShouldBeAnonymousAndVerifyDatabaseConnectivity()
    {
        using var client = _factory.CreateAnonymousClient();

        using var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
