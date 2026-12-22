using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.Events;
using FIAP.Hackaton.ONG.BFF.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FIAP.Hackaton.ONG.BFF.Application.Services;

public sealed class ProjecaoService : IProjecaoService
{
    private readonly IDashboardProjectionStore _store;
    private readonly IDashboardCache _cache;
    private readonly IBffMetrics _metrics;
    private readonly ILogger<ProjecaoService> _logger;

    public ProjecaoService(
        IDashboardProjectionStore store,
        IDashboardCache cache,
        IBffMetrics metrics,
        ILogger<ProjecaoService> logger)
    {
        _store = store;
        _cache = cache;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task ProjetarAsync(CampanhaSnapshotEvent evento, CancellationToken cancellationToken)
    {
        await _store.ProjetarCampanhaAsync(evento, cancellationToken);
        await ConcluirAsync(evento, [CacheKeys.Publico, CacheKeys.Gestor, CacheKeys.Campanha(evento.CampanhaId)], cancellationToken);
    }

    public async Task ProjetarAsync(DoadorCadastradoEvent evento, CancellationToken cancellationToken)
    {
        await _store.ProjetarDoadorAsync(evento, cancellationToken);
        await ConcluirAsync(evento, [CacheKeys.Gestor], cancellationToken);
    }

    public async Task ProjetarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken)
    {
        await _store.ProjetarDoacaoRecebidaAsync(evento, cancellationToken);
        await ConcluirAsync(evento, [CacheKeys.Gestor, CacheKeys.Doador(evento.DoadorId)], cancellationToken);
    }

    public async Task ProjetarAsync(DoacaoProcessadaEvent evento, CancellationToken cancellationToken)
    {
        await _store.ProjetarDoacaoProcessadaAsync(evento, cancellationToken);
        await ConcluirAsync(
            evento,
            [CacheKeys.Publico, CacheKeys.Gestor, CacheKeys.Doador(evento.DoadorId), CacheKeys.Campanha(evento.CampanhaId)],
            cancellationToken);
    }

    public async Task ProjetarAsync(DoacaoRejeitadaEvent evento, CancellationToken cancellationToken)
    {
        await _store.ProjetarDoacaoRejeitadaAsync(evento, cancellationToken);
        await ConcluirAsync(evento, [CacheKeys.Gestor, CacheKeys.Doador(evento.DoadorId)], cancellationToken);
    }

    private async Task ConcluirAsync(IntegrationEvent evento, IReadOnlyCollection<string> chavesInvalidadas, CancellationToken cancellationToken)
    {
        await _cache.RemoverAsync(chavesInvalidadas, cancellationToken);
        _metrics.Projecao(evento.GetType().Name);
        _logger.LogInformation(
            "Evento {Evento} {EventId} projetado no read model; cache invalidado: {Chaves}",
            evento.GetType().Name, evento.EventId, string.Join(", ", chavesInvalidadas));
    }
}
