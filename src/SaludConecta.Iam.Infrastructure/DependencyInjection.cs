using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludConecta.Iam.Application.Abstractions;
using SaludConecta.Iam.Domain.Repositories;
using SaludConecta.Iam.Infrastructure.Messaging;
using SaludConecta.Iam.Infrastructure.Observability;
using SaludConecta.Iam.Infrastructure.Persistence;
using SaludConecta.Iam.Infrastructure.Persistence.Repositories;
using SaludConecta.Iam.Infrastructure.Security;
using SaludConecta.Iam.Infrastructure.Seed;

namespace SaludConecta.Iam.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        services.AddDbContext<IamDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICorrelationContext, CorrelationContext>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IEstablishmentRepository, EstablishmentRepository>();
        services.AddScoped<IPatientIdentityRepository, PatientIdentityRepository>();
        services.AddScoped<IServiceClientRepository, ServiceClientRepository>();
        services.AddSingleton<ISecretHasher, SecretHasher>();
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<RsaSigningKeyProvider>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IRefreshTokenGenerator, RefreshTokenGenerator>();

        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
        services.AddScoped<DatabaseSeeder>();

        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));
        services.AddScoped<IIntegrationEventOutbox, OutboxWriter>();
        services.AddSingleton<IEventBusPublisher, RabbitMqEventPublisher>();
        if (configuration.GetValue(OutboxOptions.SectionName + ":DispatcherEnabled", true))
        {
            services.AddHostedService<OutboxDispatcher>();
        }

        return services;
    }
}
