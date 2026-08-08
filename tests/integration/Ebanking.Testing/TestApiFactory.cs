using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ebanking.Testing;

public sealed class TestApiFactory<TEntryPoint> : WebApplicationFactory<TEntryPoint> where TEntryPoint : class
{
    private readonly string _connectionString;
    private readonly Action<IServiceCollection>? _configureServices;

    public TestApiFactory(string connectionString, Action<IServiceCollection>? configureServices = null)
    {
        _connectionString = connectionString;
        _configureServices = configureServices;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Database", _connectionString);
        builder.UseSetting("Kafka:Enabled", "false");
        builder.UseSetting("Jwt:Secret", JwtTestToken.Secret);
        builder.UseSetting("Jwt:Issuer", "ebanking");
        builder.UseSetting("Jwt:Audience", "ebanking");
        builder.UseSetting("Ebanking:DisableOpenTelemetry", "true");
        builder.UseSetting("Urls", "http://127.0.0.1:0");

        builder.ConfigureServices(services =>
        {
            _configureServices?.Invoke(services);
        });
    }

    public async Task EnsureDatabaseCreatedAsync<TDbContext>() where TDbContext : DbContext
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
        await db.Database.EnsureCreatedAsync();
    }
}

public static class HttpClientAuthExtensions
{
    public static HttpClient WithBearer(this HttpClient client, string token)
    {
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
