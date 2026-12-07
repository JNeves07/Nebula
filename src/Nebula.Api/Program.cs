using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Nebula.Api.Middleware;
using Nebula.Api.Security;
using Nebula.Application;
using Nebula.Application.Abstractions;
using Nebula.Infrastructure;
using Nebula.Infrastructure.Persistence;
using Nebula.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 1_048_576;
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();

    var trustAllForwardedHeaders = builder.Configuration.GetValue("Security:TrustAllForwardedHeaders", false);
    if (trustAllForwardedHeaders)
    {
        // Use only when the app is reachable exclusively through a trusted reverse proxy
        // (for example Azure Container Apps ingress).
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.Any, 0));
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.IPv6Any, 0));
    }
    else
    {
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.Loopback, 8));
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.IPv6Loopback, 128));
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.Parse("10.0.0.0"), 8));
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.Parse("172.16.0.0"), 12));
        options.KnownIPNetworks.Add(new System.Net.IPNetwork(System.Net.IPAddress.Parse("192.168.0.0"), 16));
    }
});

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Nebula API",
        Version = "v1",
        Description = "Plataforma modular de vida acadêmica: identidade, acadêmico, marketplace, grupos, avaliação e agenda.",
        Contact = new OpenApiContact { Name = "João Marcelo", Url = new Uri("https://github.com/JNeves07") }
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Informe o access token JWT retornado por /api/auth/login."
    });
});

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key deve ter pelo menos 32 bytes. Defina na variável de ambiente Jwt__Key.");
}

const string developmentKey = "nebula-dev-key-change-me-please-32bytes-minimum";
if (builder.Environment.IsProduction() && string.Equals(jwt.Key, developmentKey, StringComparison.Ordinal))
{
    throw new InvalidOperationException(
        "Jwt:Key de desenvolvimento não pode ser usado em produção. Defina Jwt__Key com um segredo próprio.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<NebulaDbContext>();
                var subject = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!Guid.TryParse(subject, out var accountId))
                {
                    context.Fail("invalid_subject");
                    return;
                }

                var active = await db.Accounts
                    .AsNoTracking()
                    .AnyAsync(a => a.Id == accountId && a.IsActive, context.HttpContext.RequestAborted);

                if (!active)
                {
                    context.Fail("account_inactive");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ProfessorOrCoordinator", policy =>
        policy.RequireRole("Professor", "Coordinator", "Admin"));
    options.AddPolicy("Coordinator", policy =>
        policy.RequireRole("Coordinator", "Admin"));
    options.AddPolicy("Admin", policy =>
        policy.RequireRole("Admin"));
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
allowedOrigins = allowedOrigins
    .SelectMany(value => value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    .Where(value => !string.IsNullOrWhiteSpace(value))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("web", policy =>
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod());
    });
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        context.HttpContext.Response.ContentType = "application/problem+json";
        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "rate_limited",
            Detail = "Muitas requisições. Tente novamente em instantes.",
            Type = "https://nebula.dev/errors/rate_limited",
            Instance = context.HttpContext.Request.Path
        }, cancellationToken: token);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 240,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.AddPolicy("auth", httpContext =>
    {
        var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter($"auth:{key}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });
});

var app = builder.Build();

var swaggerEnabled = builder.Configuration.GetValue("Swagger:Enabled", builder.Environment.IsDevelopment());
var requireHttps = builder.Configuration.GetValue("Security:RequireHttps", !builder.Environment.IsDevelopment());
var seedEnabled = builder.Configuration.GetValue("Seed:Enabled", builder.Environment.IsDevelopment());
var seedPassword = builder.Configuration["Seed:DemoPassword"];

if (seedEnabled && string.IsNullOrWhiteSpace(seedPassword))
{
    throw new InvalidOperationException(
        "Seed:DemoPassword é obrigatório quando Seed:Enabled=true. Defina Seed__DemoPassword.");
}

if (seedEnabled && builder.Environment.IsProduction() && seedPassword!.Length < 12)
{
    throw new InvalidOperationException(
        "Seed:DemoPassword deve ter pelo menos 12 caracteres em produção.");
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NebulaDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await db.Database.EnsureCreatedAsync();

    if (seedEnabled)
    {
        await DbSeeder.SeedAsync(db, hasher, seedPassword!);
    }
}

app.UseForwardedHeaders();

if (requireHttps)
{
    app.UseHsts();
}

app.UseMiddleware<SecurityHeadersMiddleware>();

if (requireHttps)
{
    app.UseWhen(
        context => !context.Request.Path.StartsWithSegments("/health"),
        branch => branch.UseMiddleware<HttpsRequiredMiddleware>());
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (allowedOrigins.Length > 0)
{
    app.UseCors("web");
}

app.UseRateLimiter();

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Nebula API v1");
        options.DocumentTitle = "Nebula API";
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/", () => Results.Ok(new
{
    name = "Nebula API",
    version = "v1",
    docs = swaggerEnabled ? "/swagger" : null,
    health = "/health"
}));
app.MapGet("/health", async (NebulaDbContext db, CancellationToken ct) =>
{
    var canConnect = await db.Database.CanConnectAsync(ct);
    var payload = new
    {
        status = canConnect ? "healthy" : "unhealthy",
        timestamp = DateTimeOffset.UtcNow
    };

    return canConnect
        ? Results.Ok(payload)
        : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
});

app.Run();

public partial class Program;
