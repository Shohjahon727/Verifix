using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Verifix.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IHostEnvironment environment)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ApplicationDbContext>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        try
        {
            if (environment.IsDevelopment())
            {
                await dbContext.Database.MigrateAsync();
                logger.LogInformation("Database migration completed.");
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Database migration skipped or failed. Ensure PostgreSQL is running.");
        }
    }
}
