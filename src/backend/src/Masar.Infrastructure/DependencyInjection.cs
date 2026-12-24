using Masar.Application.Common.Interfaces;
using Masar.Domain.Common;
using Masar.Infrastructure.BackgroundJobs;
using Masar.Infrastructure.Email;
using Masar.Infrastructure.Persistence;
using Masar.Infrastructure.Persistence.Repositories;
using Masar.Infrastructure.Persistence.Seeding;
using Masar.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Masar.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var rawConnectionString = configuration["DATABASE_URL"]
            ?? configuration.GetConnectionString("MasarDb")
            ?? configuration["ConnectionStrings__MasarDb"]
            ?? configuration["DATABASE_URL_UNPOOLED"];

        if (string.IsNullOrWhiteSpace(rawConnectionString))
        {
            throw new InvalidOperationException("Connection string 'MasarDb' (or DATABASE_URL) is not configured.");
        }

        var connectionString = NormalizePostgresConnectionString(rawConnectionString);

        services.AddDbContext<MasarDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.UseVector()));

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IStudentProfileRepository, StudentProfileRepository>();
        services.AddScoped<IAssessmentRepository, AssessmentRepository>();
        services.AddScoped<ICatalogueReader, CatalogueReader>();
        services.AddScoped<CatalogueSeeder>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddSingleton<IOneTimeTokenService, OneTimeTokenService>();

        AddEmail(services, configuration);

        // Validated when the host starts: a bad interval would otherwise only
        // throw inside the background job ~30s later and stop the whole app.
        services.AddOptions<AccountPurgeOptions>()
            .Bind(configuration.GetSection(AccountPurgeOptions.SectionName))
            .Validate(
                options => !options.Enabled || options.HasValidInterval,
                $"AccountPurge:Interval must be greater than zero and at most {AccountPurgeOptions.MaxInterval}.")
            .ValidateOnStart();
        services.AddHostedService<AccountPurgeService>();

        return services;
    }

    private static void AddEmail(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOptions.SectionName);
        var options = section.Get<EmailOptions>() ?? new EmailOptions();
        services.Configure<EmailOptions>(section);

        if (!options.IsBrevo)
        {
            if (!string.Equals(options.Provider, EmailOptions.ConsoleProvider, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Email:Provider '{options.Provider}' is not supported. Use 'Console' or 'Brevo'.");
            }

            services.AddScoped<IEmailSender, ConsoleEmailSender>();
            return;
        }

        // Fail fast: a half-configured live mailer would accept registrations
        // whose verification emails silently never arrive.
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(options.ApiKey)) missing.Add("Email:ApiKey");
        if (string.IsNullOrWhiteSpace(options.FromAddress)) missing.Add("Email:FromAddress");
        if (!Uri.TryCreate(options.AppBaseUrl, UriKind.Absolute, out _)) missing.Add("Email:AppBaseUrl");
        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Email:Provider is 'Brevo' but {string.Join(", ", missing)} is not configured.");
        }

        services.AddHttpClient<IEmailSender, BrevoEmailSender>(client =>
        {
            client.BaseAddress = new Uri(BrevoEmailSender.BaseAddress);
            client.Timeout = TimeSpan.FromSeconds(10);
        });
    }

    public static string NormalizePostgresConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        var uri = new Uri(connectionString);
        var userInfo = uri.UserInfo.Split(':');
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var host = uri.Host;
        var port = uri.Port > 0 ? uri.Port : 5432;
        var database = uri.AbsolutePath.TrimStart('/');

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = host,
            Port = port,
            Database = database,
            Username = username,
            Password = password,
            SslMode = SslMode.Require
        };

        return builder.ConnectionString;
    }
}
