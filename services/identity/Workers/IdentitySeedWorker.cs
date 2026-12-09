using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using WorldSportPartners.Identity.Data;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace WorldSportPartners.Identity.Workers;

public class IdentitySeedWorker : IHostedService
{
    private readonly IServiceProvider _services;

    public IdentitySeedWorker(IServiceProvider services) => _services = services;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await db.Database.EnsureCreatedAsync(cancellationToken);

        // AspNet Identity's default EmailIndex is non-unique; enforce uniqueness at the DB
        // so concurrent registrations cannot race past RequireUniqueEmail checks.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE UNIQUE INDEX IF NOT EXISTS "IX_AspNetUsers_NormalizedEmail_Unique"
            ON "AspNetUsers" ("NormalizedEmail")
            WHERE "NormalizedEmail" IS NOT NULL;
            """, cancellationToken);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "User", "Admin" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var webOrigins = config.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ??
            [
                "http://localhost:5173",
                "http://127.0.0.1:5173",
                "https://world-sport-partners.apps.grok.bot",
                "https://table-tennis-community.apps.grok.bot"
            ];
        var adminOrigins = config.GetSection("Cors:AdminAllowedOrigins").Get<string[]>()
            ??
            [
                "http://localhost:5174",
                "http://127.0.0.1:5174",
                "https://adm-rallymate.apps.grok.bot",
                "https://adm-table-tennis-community.apps.grok.bot"
            ];

        var appManager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        if (await appManager.FindByClientIdAsync("spa", cancellationToken) is null)
        {
            var spa = new OpenIddictApplicationDescriptor
            {
                ClientId = "spa",
                DisplayName = "Table Tennis Community SPA",
                ClientType = ClientTypes.Public,
                Permissions =
                {
                    Permissions.Endpoints.Token,
                    Permissions.GrantTypes.Password,
                    Permissions.GrantTypes.RefreshToken,
                    Permissions.Scopes.Email,
                    Permissions.Scopes.Profile,
                    Permissions.Scopes.Roles,
                    Permissions.Prefixes.Scope + "api",
                    Permissions.Prefixes.Scope + "offline_access"
                }
            };
            foreach (var origin in webOrigins)
            {
                if (Uri.TryCreate(origin.TrimEnd('/') + "/", UriKind.Absolute, out var uri))
                    spa.RedirectUris.Add(uri);
            }
            await appManager.CreateAsync(spa, cancellationToken);
        }

        if (await appManager.FindByClientIdAsync("admin-spa", cancellationToken) is null)
        {
            var adminSpa = new OpenIddictApplicationDescriptor
            {
                ClientId = "admin-spa",
                DisplayName = "Table Tennis Community Admin SPA",
                ClientType = ClientTypes.Public,
                Permissions =
                {
                    Permissions.Endpoints.Token,
                    Permissions.GrantTypes.Password,
                    Permissions.GrantTypes.RefreshToken,
                    Permissions.Scopes.Email,
                    Permissions.Scopes.Profile,
                    Permissions.Scopes.Roles,
                    Permissions.Prefixes.Scope + "api",
                    Permissions.Prefixes.Scope + "offline_access"
                }
            };
            foreach (var origin in adminOrigins)
            {
                if (Uri.TryCreate(origin.TrimEnd('/') + "/", UriKind.Absolute, out var uri))
                    adminSpa.RedirectUris.Add(uri);
            }
            await appManager.CreateAsync(adminSpa, cancellationToken);
        }

        var scopeManager = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();
        if (await scopeManager.FindByNameAsync("api", cancellationToken) is null)
        {
            await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = "api",
                DisplayName = "Table Tennis Community API",
                Resources = { "api" }
            }, cancellationToken);
        }

        // Optional bootstrap admin from config
        var adminEmail = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var normalizedAdminEmail = adminEmail.Trim().ToLowerInvariant();
            var admin = await userManager.FindByEmailAsync(normalizedAdminEmail);
            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    UserName = normalizedAdminEmail,
                    Email = normalizedAdminEmail,
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(admin, adminPassword);
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
                await userManager.AddToRoleAsync(admin, "Admin");
            // Admin is a separate account type — not a partner/athlete User.
            if (await userManager.IsInRoleAsync(admin, "User"))
                await userManager.RemoveFromRoleAsync(admin, "User");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
