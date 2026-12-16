using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SchoolManagementSystem.Infrastructure.Data;

/// <summary>
/// Design-time factory, използвана от dotnet-ef за създаване на миграции.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Port=3306;Database=SchoolManagementDb;User=root;Password=;";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySQL(connectionString)
            .ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository, CompatibleMySqlHistoryRepository>()
            .Options;

        return new AppDbContext(options);
    }
}
