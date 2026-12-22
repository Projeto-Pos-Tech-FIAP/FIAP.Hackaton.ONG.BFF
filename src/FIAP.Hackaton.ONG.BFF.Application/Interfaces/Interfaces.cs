using FIAP.Hackaton.ONG.BFF.Application.DTOs;
using FIAP.Hackaton.ONG.BFF.Domain.Events;

namespace FIAP.Hackaton.ONG.BFF.Application.Interfaces;

public interface IDashboardCache
{
    Task<T?> ObterAsync<T>(string chave, CancellationToken cancellationToken) where T : class;
    Task GravarAsync<T>(string chave, T valor, TimeSpan ttl, CancellationToken cancellationToken) where T : class;
    Task RemoverAsync(IReadOnlyCollection<string> chaves, CancellationToken cancellationToken);
}

public interface IBffMetrics
{
    void Cache(string dashboard, bool hit);
    void Projecao(string evento);
}

public interface IDashboardService
{
    Task<DashboardPublicoResponse> ObterPublicoAsync(CancellationToken cancellationToken);
    Task<DashboardGestorResponse> ObterGestorAsync(CancellationToken cancellationToken);
    Task<DashboardDoadorResponse> ObterDoadorAsync(UsuarioAutenticado doador, CancellationToken cancellationToken);
    Task<DashboardCampanhaResponse> ObterCampanhaAsync(Guid campanhaId, CancellationToken cancellationToken);
}

public interface IProjecaoService
{
    Task ProjetarAsync(CampanhaSnapshotEvent evento, CancellationToken cancellationToken);
    Task ProjetarAsync(DoadorCadastradoEvent evento, CancellationToken cancellationToken);
    Task ProjetarAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken);
    Task ProjetarAsync(DoacaoProcessadaEvent evento, CancellationToken cancellationToken);
    Task ProjetarAsync(DoacaoRejeitadaEvent evento, CancellationToken cancellationToken);
}

public sealed record DashboardCacheOptions(TimeSpan Ttl);
