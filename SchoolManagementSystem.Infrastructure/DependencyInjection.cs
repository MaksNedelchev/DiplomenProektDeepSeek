using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagementSystem.Application.Interfaces;
using SchoolManagementSystem.Infrastructure.Data;

namespace SchoolManagementSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Липсва connection string 'DefaultConnection'. Конфигурирайте го в appsettings.json или чрез user-secrets/environment variable.");
        }

        services.AddDbContext<AppDbContext>(options => options
            .UseMySQL(connectionString)
            .ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository, CompatibleMySqlHistoryRepository>());
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddSingleton<IScheduleLock>(_ => new MySqlScheduleLock(connectionString));

        return services;
    }
}
