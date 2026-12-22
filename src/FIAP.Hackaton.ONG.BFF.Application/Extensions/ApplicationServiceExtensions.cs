using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FIAP.Hackaton.ONG.BFF.Application.Extensions;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services, TimeSpan ttlCache)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(new DashboardCacheOptions(ttlCache));
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IProjecaoService, ProjecaoService>();
        return services;
    }
}
