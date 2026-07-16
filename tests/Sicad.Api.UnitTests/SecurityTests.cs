using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Sicad.Api.Configuration;
using Sicad.Api.Domain;
using Sicad.Api.Services;

namespace Sicad.Api.UnitTests;

public sealed class SecurityTests
{
    private const string StrongPassword = "Correct-Horse-9-Battery!";

    [Fact]
    public void PasswordHasher_UsesSaltedAdaptiveHash()
    {
        var hasher = new PasswordHasher<ApplicationUser>();
        var user = NewUser();

        var first = hasher.HashPassword(user, StrongPassword);
        var second = hasher.HashPassword(user, StrongPassword);

        Assert.NotEqual(first, second);
        Assert.DoesNotContain(StrongPassword, first, StringComparison.Ordinal);
        Assert.Equal(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(user, first, StrongPassword));
    }

    [Fact]
    public void JwtToken_ContainsRoleSubjectAndSecurityStamp()
    {
        var now = new DateTimeOffset(2026, 7, 16, 12, 0, 0, TimeSpan.Zero);
        var options = Options.Create(new JwtOptions
        {
            Key = "test-only-signing-key-with-more-than-32-bytes!",
            Issuer = "tests",
            Audience = "tests-client",
            ExpirationMinutes = 30
        });
        var user = NewUser();
        user.SecurityStamp = "stamp-123";
        var service = new JwtTokenService(options, new FixedTimeProvider(now));

        var response = service.Create(user, RoleNames.Administrador, null);
        var token = new JwtSecurityTokenHandler().ReadJwtToken(response.Token);

        Assert.Equal(user.Id.ToString(), token.Claims.Single(x => x.Type == "sub").Value);
        Assert.Equal(RoleNames.Administrador, token.Claims.Single(x => x.Type == "role").Value);
        Assert.Equal("stamp-123", token.Claims.Single(x => x.Type == "sstamp").Value);
        Assert.Equal(now.AddMinutes(30), response.ExpiresAt);
    }

    private static ApplicationUser NewUser() => new()
    {
        Id = Guid.NewGuid(),
        UserName = "admin",
        Email = "admin@example.edu"
    };

    private sealed class FixedTimeProvider(DateTimeOffset value) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => value;
    }
}
