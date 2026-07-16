using Microsoft.EntityFrameworkCore;
using Sicad.Api.Data;
using Sicad.Api.Domain;

namespace Sicad.Api.UnitTests;

public sealed class ModelConfigurationTests
{
    [Fact]
    public void Model_UsesSicadSchemaAndFilteredSoftDeleteIndexes()
    {
        using var db = CreateDbContext();
        var docente = db.Model.FindEntityType(typeof(Docente));
        Assert.NotNull(docente);
        Assert.Equal("sicad", docente.GetSchema());
        Assert.Contains(docente.GetIndexes(), index =>
            index.IsUnique && index.GetFilter()?.Contains("DeletedAt", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void ApplicationUser_NormalizedEmailIndex_IsUniqueForNonDeletedUsers()
    {
        using var db = CreateDbContext();
        var user = db.Model.FindEntityType(typeof(ApplicationUser));
        Assert.NotNull(user);
        var emailIndex = Assert.Single(user.GetIndexes(), index =>
            index.Properties.Count == 1
            && index.Properties[0].Name == nameof(ApplicationUser.NormalizedEmail));
        var userNameIndex = Assert.Single(user.GetIndexes(), index =>
            index.Properties.Count == 1
            && index.Properties[0].Name == nameof(ApplicationUser.NormalizedUserName));

        Assert.True(emailIndex.IsUnique);
        Assert.Equal("EmailIndex", emailIndex.GetDatabaseName());
        Assert.Contains("DeletedAt", emailIndex.GetFilter() ?? string.Empty, StringComparison.Ordinal);
        Assert.True(userNameIndex.IsUnique);
        Assert.Equal("UserNameIndex", userNameIndex.GetDatabaseName());
        Assert.Contains("DeletedAt", userNameIndex.GetFilter() ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void MigrationAssembly_ContainsInitialMigration()
    {
        using var db = CreateDbContext();
        Assert.Contains(db.Database.GetMigrations(), migration => migration.EndsWith("_InitialCreate", StringComparison.Ordinal));
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=sicad_model_tests;Username=sicad_model_tests",
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "sicad"))
            .Options;
        return new ApplicationDbContext(options);
    }
}
