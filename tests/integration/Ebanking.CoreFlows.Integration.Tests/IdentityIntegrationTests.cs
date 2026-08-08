extern alias IdentityApi;

using System.Net;
using System.Net.Http.Json;
using Ebanking.Testing;

namespace Ebanking.CoreFlows.Integration.Tests;

[Collection(PostgresCollection.Name)]
public sealed class IdentityIntegrationTests
{
    private readonly PostgresFixture _postgres;

    public IdentityIntegrationTests(PostgresFixture postgres) => _postgres = postgres;

    [Fact]
    public async Task Login_seeded_customer_returns_jwt()
    {
        SkipIfNoDocker();
        var cs = await _postgres.CreateDatabaseAsync($"identity_{Guid.NewGuid():N}");
        await using var factory = new TestApiFactory<IdentityApi::Program>(cs);
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/identity/login", new
        {
            email = "customer@ebank.local",
            password = "Customer123!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.False(string.IsNullOrWhiteSpace(body?.AccessToken));
    }

    [Fact]
    public async Task Register_and_login_new_user()
    {
        SkipIfNoDocker();
        var cs = await _postgres.CreateDatabaseAsync($"identity_{Guid.NewGuid():N}");
        await using var factory = new TestApiFactory<IdentityApi::Program>(cs);
        var client = factory.CreateClient();
        var email = $"user_{Guid.NewGuid():N}@ebank.test";

        var register = await client.PostAsJsonAsync("/identity/register", new
        {
            email,
            password = "Customer123!",
            role = "Customer"
        });
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await client.PostAsJsonAsync("/identity/login", new { email, password = "Customer123!" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    private void SkipIfNoDocker()
    {
        if (!_postgres.IsAvailable)
            Assert.Fail($"PostgreSQL Testcontainers unavailable: {_postgres.UnavailableReason}. Start Docker Desktop and re-run.");
    }

    private sealed record LoginResponse(string AccessToken, int ExpiresIn);
}
