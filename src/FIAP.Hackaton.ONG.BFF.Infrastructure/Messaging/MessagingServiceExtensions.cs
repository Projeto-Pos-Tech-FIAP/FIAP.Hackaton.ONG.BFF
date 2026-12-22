using FIAP.Hackaton.ONG.BFF.Infrastructure.Messaging.Consumers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Messaging;

public static class MessagingServiceExtensions
{
    public static IServiceCollection AddRabbitMqMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqSettings>(configuration.GetSection(RabbitMqSettings.SectionName));
        services.AddSingleton<IRabbitMqConnection, RabbitMqConnection>();
        services.AddSingleton<RabbitMqTopologyState>();
        services.AddSingleton<RabbitMqConsumerState>();
        services.AddHostedService<RabbitMqTopologyInitializer>();
        services.AddHostedService<DashboardEventsConsumer>();
        return services;
    }
}
