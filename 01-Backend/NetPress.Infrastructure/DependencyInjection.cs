using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetPress.Domain.Interfaces;
using NetPress.Infrastructure.Data;
using NetPress.Infrastructure.Repositories;

namespace NetPress.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Branche la base MySQL (XAMPP) et les dépôts génériques.</summary>
    public static IServiceCollection AddNetPressInfrastructure(
        this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<NetPressDbContext>(options =>
            options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        return services;
    }
}
