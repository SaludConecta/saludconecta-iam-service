using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SaludConecta.Iam.Infrastructure.Seed;

namespace SaludConecta.Iam.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>Applies pending migrations (if enabled) and the seed (if enabled).</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        if (provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup)
        {
            await provider.GetRequiredService<IamDbContext>().Database.MigrateAsync(cancellationToken);
        }

        await provider.GetRequiredService<DatabaseSeeder>().SeedAsync(cancellationToken);
    }
}
