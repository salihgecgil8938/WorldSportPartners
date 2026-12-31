using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using WorldSportPartners.Api.Services;
using WorldSportPartners.Application;
using WorldSportPartners.Infrastructure.DependencyInjection;
using WorldSportPartners.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var listenPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(listenPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{listenPort}");
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpClient();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<HomeSnapshotCache>();

var identityAuthority = builder.Configuration["Auth:Authority"] ?? "http://localhost:5200";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var authority = identityAuthority.TrimEnd('/');
        options.Authority = authority;
        // Prefer HTTPS metadata even when Identity is behind a TLS-terminating proxy.
        options.RequireHttpsMetadata = authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        options.MetadataAddress = authority + "/.well-known/openid-configuration";
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidIssuers =
            [
                authority + "/",
                authority,
                "http://localhost:5200/",
                "http://127.0.0.1:5200/"
            ],
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ??
    [
        "http://localhost:5173",
        "http://127.0.0.1:5173",
        "http://localhost:5174",
        "http://127.0.0.1:5174",
        "https://world-sport-partners.apps.grok.bot",
        "https://table-tennis-community.apps.grok.bot",
        "https://adm-rallymate.apps.grok.bot",
        "https://adm-table-tennis-community.apps.grok.bot",
        "https://tabletenniscommunity.pages.dev",
        "https://tabletenniscommunity.fly.dev"
    ];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

app.UseForwardedHeaders();

await DbSeeder.SeedAsync(app.Services);

// Warm homepage cache so the first visitor is not blocked on Neon COUNTs.
_ = Task.Run(async () =>
{
    try
    {
        var cache = app.Services.GetRequiredService<HomeSnapshotCache>();
        await cache.WarmAsync();
    }
    catch (Exception ex)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("HomeSnapshotCache");
        logger.LogWarning(ex, "Homepage cache warm-up failed");
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "api" }));

app.Run();
