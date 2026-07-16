using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Sicad.Api.Configuration;
using Sicad.Api.Data;
using Sicad.Api.Domain;
using Sicad.Api.Infrastructure;
using Sicad.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Configure ConnectionStrings__DefaultConnection mediante una variable de entorno o un proveedor de secretos.");
}

NpgsqlConnectionStringBuilder parsedConnectionString;
try
{
    parsedConnectionString = new NpgsqlConnectionStringBuilder(connectionString);
}
catch (ArgumentException exception)
{
    throw new InvalidOperationException("ConnectionStrings__DefaultConnection no tiene un formato válido.", exception);
}
var databasePassword = parsedConnectionString.Password;
if (string.IsNullOrWhiteSpace(databasePassword)
    || databasePassword.StartsWith("replace-", StringComparison.OrdinalIgnoreCase)
    || databasePassword.StartsWith('<'))
{
    throw new InvalidOperationException(
        "La contraseña PostgreSQL conserva un valor de ejemplo; reemplácela por un secreto aleatorio.");
}

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "sicad")));

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._";
        options.Password.RequiredLength = 12;
        options.Password.RequiredUniqueChars = 4;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException("Configure Jwt__Key con al menos 32 bytes mediante un proveedor de secretos.");
}
if (jwt.Key.StartsWith("replace-", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("Jwt__Key conserva un valor de ejemplo; reemplácelo por un secreto aleatorio.");
}

var seedConfiguration = builder.Configuration.GetSection(SeedOptions.SectionName).Get<SeedOptions>() ?? new SeedOptions();
if ((seedConfiguration.AdminEmail?.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase) ?? false)
    || (seedConfiguration.AdminUsername?.StartsWith("replace-", StringComparison.OrdinalIgnoreCase) ?? false)
    || (seedConfiguration.AdminPassword?.StartsWith("replace-", StringComparison.OrdinalIgnoreCase) ?? false))
{
    throw new InvalidOperationException(
        "La configuración Seed conserva valores de ejemplo. Reemplácelos o deje los tres valores vacíos.");
}
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var subject = context.Principal?.FindFirst("sub")?.Value;
                var stamp = context.Principal?.FindFirst("sstamp")?.Value;
                var claimedRole = context.Principal?.FindFirst("role")?.Value;
                if (!Guid.TryParse(subject, out var userId))
                {
                    context.Fail("Token sin sujeto válido.");
                    return;
                }

                var manager = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<ApplicationUser>>();
                var user = await manager.FindByIdAsync(userId.ToString());
                if (user is null || !user.Activo || user.DeletedAt is not null
                    || !string.Equals(user.SecurityStamp, stamp, StringComparison.Ordinal))
                {
                    context.Fail("La sesión fue revocada.");
                    return;
                }

                var currentRoles = await manager.GetRolesAsync(user);
                if (currentRoles.Count != 1
                    || claimedRole is null
                    || !string.Equals(currentRoles[0], claimedRole, StringComparison.Ordinal))
                {
                    context.Fail("Los permisos de la sesión ya no son válidos.");
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await Results.Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "No autenticado",
                    detail: "Se requiere un token válido para acceder al recurso.")
                    .ExecuteAsync(context.HttpContext);
            },
            OnForbidden = context => Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Acceso denegado",
                detail: "El usuario no tiene permisos para realizar esta operación.")
                .ExecuteAsync(context.HttpContext)
        };
    });

builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build())
    .AddPolicy(PolicyNames.Administracion, policy => policy.RequireRole(RoleNames.Administrador))
    .AddPolicy(PolicyNames.GestionAcademica,
        policy => policy.RequireRole(RoleNames.Administrador, RoleNames.Supervisor))
    .AddPolicy(PolicyNames.RegistroAsistencia,
        policy => policy.RequireRole(RoleNames.Administrador, RoleNames.Supervisor, RoleNames.Docente));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    foreach (var value in builder.Configuration.GetSection("Proxy:KnownProxies").Get<string[]>() ?? [])
    {
        if (System.Net.IPAddress.TryParse(value, out var address)) options.KnownProxies.Add(address);
    }
    foreach (var value in builder.Configuration.GetSection("Proxy:KnownNetworks").Get<string[]>() ?? [])
    {
        if (System.Net.IPNetwork.TryParse(value, out var network)) options.KnownIPNetworks.Add(network);
    }
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    }
}));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        await Results.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "Demasiadas solicitudes",
            detail: "Se excedió temporalmente el límite de solicitudes. Inténtelo nuevamente más tarde.")
            .ExecuteAsync(context.HttpContext);
    };
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        if (context.Request.Path.StartsWithSegments("/health"))
            return RateLimitPartition.GetNoLimiter("health");
        return RateLimitPartition.GetFixedWindowLimiter(
            context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 120,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
    options.AddPolicy("login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("postgresql", tags: ["ready"]);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(_ => TimeZoneInfo.FindSystemTimeZoneById(
    builder.Configuration["App:TimeZoneId"] ?? "America/Lima"));
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IHorarioConflictService, HorarioConflictService>();
builder.Services.AddScoped<DatabaseInitializer>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(async context =>
{
    if (context.HttpContext.Response.HasStarted) return;
    var status = context.HttpContext.Response.StatusCode;
    await Results.Problem(
        statusCode: status,
        title: status == StatusCodes.Status404NotFound ? "Recurso no encontrado" : "Solicitud rechazada")
        .ExecuteAsync(context.HttpContext);
});
app.UseForwardedHeaders();
app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
}).AllowAnonymous();
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
}

await app.RunAsync();

public partial class Program;
