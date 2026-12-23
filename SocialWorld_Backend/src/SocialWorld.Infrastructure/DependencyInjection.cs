using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SocialWorld.Application.Common.Persistence;
using SocialWorld.Application.Common.Email;
using SocialWorld.Infrastructure.Email;
using SocialWorld.Infrastructure.Identity;
using SocialWorld.Infrastructure.Persistence;

namespace SocialWorld.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString,
        IConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<SocialWorldDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
            {
                sql.UseCompatibilityLevel(160);
                sql.CommandTimeout(5);
            }));
        services.AddScoped<IDatabaseReadinessProbe, DatabaseReadinessProbe>();

        var dataProtection = services.AddDataProtection()
            .SetApplicationName("SocialWorld");
        var keyDirectory = configuration?["DataProtection:KeyDirectory"];
        if (!string.IsNullOrWhiteSpace(keyDirectory))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(Path.GetFullPath(keyDirectory)));
        }
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                // Keep runtime Identity aligned with the reviewed Phase 2 migration.
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
                options.Stores.MaxLengthForKeys = 128;
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters =
                    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_";
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddSignInManager()
            .AddEntityFrameworkStores<SocialWorldDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = TimeSpan.FromHours(1));
        services.AddSingleton<DevelopmentEmailSink>();
        services.AddSingleton<IEmailSender>(provider => provider.GetRequiredService<DevelopmentEmailSink>());

        return services;
    }
}
