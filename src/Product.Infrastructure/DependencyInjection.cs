using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Product.Application.Abstractions;
using Product.Infrastructure.Persistence;
using Product.Infrastructure.Time;

namespace Product.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddSingleton<SqliteConnectionFactory>();
        services.AddSingleton<IWarehouseQueries, DapperWarehouseQueries>();
        services.AddSingleton<IWarehouseUnitOfWorkFactory, SqliteWarehouseUnitOfWorkFactory>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddHostedService<DatabaseInitializationHostedService>();
        return services;
    }
}
