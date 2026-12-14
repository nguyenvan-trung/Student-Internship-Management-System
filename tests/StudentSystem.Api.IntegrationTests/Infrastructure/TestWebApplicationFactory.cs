using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudentSystem.Api.Contracts;
using StudentSystem.Application.Abstractions.Time;
using StudentSystem.Infrastructure.Persistence;

namespace StudentSystem.Api.IntegrationTests.Infrastructure;

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;

    public void AdvanceDays(double days) => UtcNow = UtcNow.AddDays(days);
}

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"sims_test_{Guid.NewGuid():N}.db");

    public FakeClock Clock { get; } = new();

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            // Force isolated SQLite DB per test class so tests NEVER touch Neon or local dev DB
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Sqlite",
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_dbPath}",
                ["Jwt:Issuer"] = "StudentSystem.Api",
                ["Jwt:Audience"] = "StudentSystem.Client",
                ["Jwt:SecretKey"] = "IntegrationTest-SuperSecretKey-AtLeast32Chars!",
                ["Jwt:AccessTokenMinutes"] = "30",
                ["Jwt:RefreshTokenDays"] = "7",
                ["Swagger:Enabled"] = "true"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<StudentSystemDbContext>>();
            services.RemoveAll<DbContextOptions<StudentSystemDbContext>>();
            services.AddDbContext<StudentSystemDbContext>(options =>
                options.UseSqlite($"Data Source={_dbPath}"));

            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(Clock);

            services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                options.TokenValidationParameters.LifetimeValidator = (notBefore, expires, _, _) =>
                {
                    var now = Clock.UtcNow.UtcDateTime;
                    if (notBefore.HasValue && now < notBefore.Value.AddMinutes(-5))
                        return false;
                    // Allow tokens issued before FakeClock.AdvanceDays during deadline tests
                    return true;
                };
            });
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        TryDeleteFile(_dbPath);
        TryDeleteFile(_dbPath + "-shm");
        TryDeleteFile(_dbPath + "-wal");
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // Best-effort cleanup of temp SQLite files on Windows
        }
    }
}

public static class HttpClientTestExtensions
{
    public static async Task<AuthTokenResponse> LoginAsAsync(this HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthTokenResponse>(TestWebApplicationFactory.JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize AuthTokenResponse.");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return auth;
    }

    public static void ClearAuth(this HttpClient client)
    {
        client.DefaultRequestHeaders.Authorization = null;
    }

    public static async Task<T> ReadJsonAsync<T>(this HttpResponseMessage response)
    {
        var value = await response.Content.ReadFromJsonAsync<T>(TestWebApplicationFactory.JsonOptions);
        return value ?? throw new InvalidOperationException($"Failed to deserialize {typeof(T).Name}.");
    }
}
