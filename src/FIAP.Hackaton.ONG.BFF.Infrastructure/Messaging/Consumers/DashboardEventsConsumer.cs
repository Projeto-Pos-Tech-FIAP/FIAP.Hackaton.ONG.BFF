using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Messaging.Consumers;

public class DashboardEventsConsumer : RabbitMqConsumer
{
    private readonly IServiceScopeFactory _scopeFactory;

    public DashboardEventsConsumer(
        IServiceScopeFactory scopeFactory,
        IRabbitMqConnection connection,
        RabbitMqTopologyState topology,
        RabbitMqConsumerState state,
        IOptions<RabbitMqSettings> options,
        ILogger<DashboardEventsConsumer> logger)
        : base(connection, topology, state, options, logger)
    {
        _scopeFactory = scopeFactory;
    }

    protected override string Fila => RabbitMqTopology.FilaBffDashboard;

    protected override async Task ProcessarAsync(MensagemRecebida mensagem, CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var projecao = scope.ServiceProvider.GetRequiredService<IProjecaoService>();

        switch (mensagem.RoutingKey)
        {
            case RoutingKeys.CampanhaCriada:
                await projecao.ProjetarAsync(MessageSerializer.Desserializar<CampanhaCriadaEvent>(mensagem.Corpo), cancellationToken);
                break;
            case RoutingKeys.CampanhaAtualizada:
                await projecao.ProjetarAsync(MessageSerializer.Desserializar<CampanhaAtualizadaEvent>(mensagem.Corpo), cancellationToken);
                break;
            case RoutingKeys.DoadorCadastrado:
                await projecao.ProjetarAsync(MessageSerializer.Desserializar<DoadorCadastradoEvent>(mensagem.Corpo), cancellationToken);
                break;
            case RoutingKeys.DoacaoRecebida:
                await projecao.ProjetarAsync(MessageSerializer.Desserializar<DoacaoRecebidaEvent>(mensagem.Corpo), cancellationToken);
                break;
            case RoutingKeys.DoacaoProcessada:
                await projecao.ProjetarAsync(MessageSerializer.Desserializar<DoacaoProcessadaEvent>(mensagem.Corpo), cancellationToken);
                break;
            case RoutingKeys.DoacaoRejeitada:
                await projecao.ProjetarAsync(MessageSerializer.Desserializar<DoacaoRejeitadaEvent>(mensagem.Corpo), cancellationToken);
                break;
            default:
                throw new MensagemInvalidaException($"Routing key não suportada pelo BFF: {mensagem.RoutingKey}.");
        }
    }
}
