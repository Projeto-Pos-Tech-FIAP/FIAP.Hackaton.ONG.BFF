using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.Interfaces;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Cache;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Messaging.Consumers;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Observability;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using StackExchange.Redis;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        MongoConfiguration.Registrar();

        services.Configure<MongoDbSettings>(configuration.GetSection(MongoDbSettings.SectionName));
        services.AddSingleton<IMongoClient>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
            var clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            clientSettings.ApplicationName = "bff";
            return new MongoClient(clientSettings);
        });
        services.AddSingleton<MongoDbContext>();
        services.AddScoped<DashboardReadStore>();
        services.AddScoped<IDashboardProjectionStore>(sp => sp.GetRequiredService<DashboardReadStore>());
        services.AddScoped<IDashboardQueryStore>(sp => sp.GetRequiredService<DashboardReadStore>());
        services.AddHostedService<MongoIndexesInitializer>();

        services.Configure<RedisSettings>(configuration.GetSection(RedisSettings.SectionName));
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var settings = sp.GetRequiredService<IOptions<RedisSettings>>().Value;
            var options = ConfigurationOptions.Parse(settings.ConnectionString);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 3000;
            options.SyncTimeout = 2000;
            options.AsyncTimeout = 2000;
            options.ClientName = "bff";
            return ConnectionMultiplexer.Connect(options);
        });
        services.AddSingleton<IDashboardCache, RedisDashboardCache>();

        services.AddRabbitMqMessaging(configuration);
        services.AddSingleton<IBffMetrics, BffMetrics>();

        return services;
    }

    public static TimeSpan ObterTtlCache(this IConfiguration configuration) =>
        TimeSpan.FromSeconds(Math.Max(1, configuration.GetValue($"{RedisSettings.SectionName}:{nameof(RedisSettings.TtlSegundos)}", 30)));

    public static IHealthChecksBuilder AddInfrastructureChecks(this IHealthChecksBuilder builder) =>
        builder
            .AddCheck<MongoHealthCheck>("mongodb", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<RabbitMqHealthCheck>("rabbitmq", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<RabbitMqConsumersHealthCheck>("rabbitmq-consumer", HealthStatus.Unhealthy, ["ready"], TimeSpan.FromSeconds(5))
            .AddCheck<RedisHealthCheck>("redis", HealthStatus.Degraded, ["ready"], TimeSpan.FromSeconds(5));
}
