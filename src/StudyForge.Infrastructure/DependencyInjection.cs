
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StudyForge.Application.Authentication;
using StudyForge.Application.AI;
using StudyForge.Infrastructure.Authentication;
using StudyForge.Infrastructure.AI;
using StudyForge.Infrastructure.Identity;
using StudyForge.Infrastructure.Persistence;

namespace StudyForge.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("StudyForgeDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'StudyForgeDb' was not configured.");
        }

        services.AddDbContext<StudyForgeDbContext>(
            options => options.UseSqlite(connectionString));

        services.Configure<JwtOptions>(
            configuration.GetSection(JwtOptions.SectionName));
        services.Configure<AiGenerationOptions>(
            configuration.GetSection(AiGenerationOptions.SectionName));

        // AI Practice Generator: Gemini
        services.AddHttpClient<IQuestionGenerationService, AiQuestionGenerationService>(
            (serviceProvider, client) =>
            {
                var ai = configuration
                    .GetSection(AiGenerationOptions.SectionName)
                    .Get<AiGenerationOptions>() ?? new AiGenerationOptions();

                client.Timeout = TimeSpan.FromSeconds(
                    Math.Clamp(ai.TimeoutSeconds, 5, 180));
            });

        // StudyForge Assistant: Tavily research + Gemini answers.
        services.AddHttpClient<AssistantResearchService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(90);
        });

        services.AddIdentityCore<StudyForgeUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            options.Lockout.AllowedForNewUsers = true;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<StudyForgeDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
