using FIAP.Hackaton.ONG.BFF.Domain.Events;
using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;

namespace FIAP.Hackaton.ONG.BFF.Domain.Interfaces;

public interface IDashboardProjectionStore
{
    Task ProjetarCampanhaAsync(CampanhaSnapshotEvent evento, CancellationToken cancellationToken);
    Task ProjetarDoadorAsync(DoadorCadastradoEvent evento, CancellationToken cancellationToken);
    Task ProjetarDoacaoRecebidaAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken);
    Task ProjetarDoacaoProcessadaAsync(DoacaoProcessadaEvent evento, CancellationToken cancellationToken);
    Task ProjetarDoacaoRejeitadaAsync(DoacaoRejeitadaEvent evento, CancellationToken cancellationToken);
}

public interface IDashboardQueryStore
{
    Task<IReadOnlyList<CampanhaResumo>> ListarCampanhasAsync(string? status, CancellationToken cancellationToken);
    Task<CampanhaResumo?> ObterCampanhaAsync(Guid id, CancellationToken cancellationToken);
    Task<TotaisDoacoes> ObterTotaisAsync(FiltroDoacoes filtro, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<StatusDoacao, int>> ContarDoacoesPorStatusAsync(FiltroDoacoes filtro, CancellationToken cancellationToken);
    Task<IReadOnlyList<DoacaoResumo>> ListarDoacoesRecentesAsync(FiltroDoacoes filtro, int limite, CancellationToken cancellationToken);
    Task<IReadOnlyList<ValorNoTempo>> ListarValoresProcessadosDesdeAsync(DateTime desde, Guid? campanhaId, CancellationToken cancellationToken);
    Task<IReadOnlyList<DoadorRanking>> ListarTopDoadoresAsync(int limite, CancellationToken cancellationToken);
    Task<IReadOnlyList<ApoioCampanha>> ListarApoiosDoDoadorAsync(string doadorId, CancellationToken cancellationToken);
    Task<long> ContarDoadoresAsync(CancellationToken cancellationToken);
}
