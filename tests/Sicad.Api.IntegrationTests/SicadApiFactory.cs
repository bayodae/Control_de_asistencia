using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Sicad.Api.Data;

namespace Sicad.Api.IntegrationTests;

public sealed class SicadApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"sicad-tests-{Guid.NewGuid()}";
    public const string AdminEmail = "admin.integration@example.edu";
    public const string AdminPassword = "Admin-Integration-2026!";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=unused;Database=unused;Username=unused;Password=unused");
        builder.UseSetting("Jwt:Key", "integration-test-signing-key-more-than-32-bytes!");
        builder.UseSetting("Jwt:Issuer", "Sicad.IntegrationTests");
        builder.UseSetting("Jwt:Audience", "Sicad.IntegrationTests.Client");
        builder.UseSetting("Database:ApplyMigrations", "false");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminUsername", "admin.integration");
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}
