using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorldSportPartners.Identity.Data;
using WorldSportPartners.Identity.Services;
using WorldSportPartners.Identity.Workers;
using static OpenIddict.Abstractions.OpenIddictConstants;

var builder = WebApplication.CreateBuilder(args);

// Fly / reverse proxies terminate TLS; OpenIddict discovery must advertise https:// endpoints.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=worldsportpartners_identity;Username=postgres;Password=postgres";

builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<TurnstileOptions>(builder.Configuration.GetSection("Turnstile"));
builder.Services.AddHttpClient();
builder.Services.AddScoped<IAppEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<ITurnstileValidator, TurnstileValidator>();

builder.Services.AddDbContext<IdentityDbContext>(options =>
{
    options.UseNpgsql(connectionString);
    options.UseOpenIddict();
});

// Persist Identity email/password tokens across Fly auto-stop restarts.
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<IdentityDbContext>()
    .SetApplicationName("TableTennisCommunity.Identity");

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedEmail = true;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<IdentityDbContext>()
    .AddDefaultTokenProviders();

// API clients use bearer tokens — never redirect to a cookie login page.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore().UseDbContext<IdentityDbContext>();
    })
    .AddServer(options =>
    {
        var issuer = builder.Configuration["Auth:Issuer"] ?? "http://localhost:5200/";
        options.SetIssuer(new Uri(issuer));
        options.SetTokenEndpointUris("/connect/token");

        options.AllowPasswordFlow()
               .AllowRefreshTokenFlow();

        options.RegisterScopes(Scopes.Email, Scopes.Profile, Scopes.Roles, "api");

        // Prefer persisted PFX from secrets (Fly auto-stop otherwise regenerates development certs
        // and access tokens stop validating with "The signature key was not found").
        var signingPfx = builder.Configuration["Auth:SigningCertificate"];
        var encryptionPfx = builder.Configuration["Auth:EncryptionCertificate"];
        var certPassword = builder.Configuration["Auth:CertificatePassword"] ?? "";
        if (!string.IsNullOrWhiteSpace(signingPfx) && !string.IsNullOrWhiteSpace(encryptionPfx))
        {
            options.AddSigningCertificate(LoadCertificate(signingPfx, certPassword));
            options.AddEncryptionCertificate(LoadCertificate(encryptionPfx, certPassword));
        }
        else
        {
            options.AddDevelopmentEncryptionCertificate()
                   .AddDevelopmentSigningCertificate();
        }

        options.DisableAccessTokenEncryption();

        options.UseAspNetCore()
               .EnableTokenEndpointPassthrough()
               .DisableTransportSecurityRequirement();
    })
    .AddValidation(options =>
    {
        options.UseLocalServer();
        options.UseAspNetCore();
    });

// AddIdentity sets cookie defaults; override so [Authorize] accepts access tokens.
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = OpenIddict.Validation.AspNetCore.OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIddict.Validation.AspNetCore.OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
});

builder.Services.AddControllers();

var corsOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .Concat(builder.Configuration.GetSection("Cors:AdminAllowedOrigins").Get<string[]>() ?? [])
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
if (corsOrigins.Length == 0)
{
    corsOrigins =
    [
        "http://localhost:5173",
        "http://127.0.0.1:5173",
        "http://localhost:5174",
        "http://127.0.0.1:5174",
        "https://tabletenniscommunity.pages.dev",
        "https://adm-tabletenniscommunity.pages.dev",
        "https://tabletenniscommunity.fly.dev",
        "https://world-sport-partners.apps.grok.bot",
        "https://table-tennis-community.apps.grok.bot",
        "https://adm-rallymate.apps.grok.bot",
        "https://adm-table-tennis-community.apps.grok.bot"
    ];
}

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(p =>
        p.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});
builder.Services.AddHostedService<IdentitySeedWorker>();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "identity" }));
app.MapControllers();

app.Run();

static X509Certificate2 LoadCertificate(string base64OrPath, string password)
{
    byte[] bytes;
    if (File.Exists(base64OrPath))
        bytes = File.ReadAllBytes(base64OrPath);
    else
        bytes = Convert.FromBase64String(base64OrPath.Trim());

    return new X509Certificate2(
        bytes,
        password,
        X509KeyStorageFlags.EphemeralKeySet | X509KeyStorageFlags.Exportable);
}
