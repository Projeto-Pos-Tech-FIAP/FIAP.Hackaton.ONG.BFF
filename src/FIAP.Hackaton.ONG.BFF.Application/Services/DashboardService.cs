using FIAP.Hackaton.ONG.BFF.Application.DTOs;
using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.Exceptions;
using FIAP.Hackaton.ONG.BFF.Domain.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;

namespace FIAP.Hackaton.ONG.BFF.Application.Services;

public sealed class DashboardService : IDashboardService
{
    public static readonly TimeSpan FusoBrasilia = TimeSpan.FromHours(-3);
    public const int DiasSerieHistorica = 30;
    public const int DiasEncerrandoEmBreve = 7;

    private static readonly string[] StatusCampanha = ["Ativa", "Concluida", "Cancelada"];

    private readonly IDashboardQueryStore _store;
    private readonly IDashboardCache _cache;
    private readonly IBffMetrics _metrics;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _ttl;

    public DashboardService(
        IDashboardQueryStore store,
        IDashboardCache cache,
        IBffMetrics metrics,
        TimeProvider timeProvider,
        DashboardCacheOptions options)
    {
        _store = store;
        _cache = cache;
        _metrics = metrics;
        _timeProvider = timeProvider;
        _ttl = options.Ttl;
    }

    public Task<DashboardPublicoResponse> ObterPublicoAsync(CancellationToken cancellationToken) =>
        ObterOuCalcularAsync(CacheKeys.Publico, "publico", ComporPublicoAsync, cancellationToken);

    public Task<DashboardGestorResponse> ObterGestorAsync(CancellationToken cancellationToken) =>
        ObterOuCalcularAsync(CacheKeys.Gestor, "gestor", ComporGestorAsync, cancellationToken);

    public Task<DashboardDoadorResponse> ObterDoadorAsync(UsuarioAutenticado doador, CancellationToken cancellationToken) =>
        ObterOuCalcularAsync(CacheKeys.Doador(doador.Id), "doador", ct => ComporDoadorAsync(doador, ct), cancellationToken);

    public Task<DashboardCampanhaResponse> ObterCampanhaAsync(Guid campanhaId, CancellationToken cancellationToken) =>
        ObterOuCalcularAsync(CacheKeys.Campanha(campanhaId), "campanha", ct => ComporCampanhaAsync(campanhaId, ct), cancellationToken);

    private async Task<T> ObterOuCalcularAsync<T>(
        string chave,
        string dashboard,
        Func<CancellationToken, Task<T>> calcular,
        CancellationToken cancellationToken) where T : class
    {
        var emCache = await _cache.ObterAsync<T>(chave, cancellationToken);
        _metrics.Cache(dashboard, emCache is not null);

        if (emCache is not null)
            return emCache;

        var calculado = await calcular(cancellationToken);
        await _cache.GravarAsync(chave, calculado, _ttl, cancellationToken);
        return calculado;
    }

    private async Task<DashboardPublicoResponse> ComporPublicoAsync(CancellationToken cancellationToken)
    {
        var agora = Agora();
        var ativas = await _store.ListarCampanhasAsync("Ativa", cancellationToken);
        var totais = await _store.ObterTotaisAsync(new FiltroDoacoes(ApenasProcessadas: true), cancellationToken);
        var recentes = await _store.ListarDoacoesRecentesAsync(new FiltroDoacoes(ApenasProcessadas: true), 10, cancellationToken);

        return new DashboardPublicoResponse(
            totais.Total,
            totais.Quantidade,
            totais.Doadores,
            ativas.Count,
            ativas.OrderBy(c => c.DataFim).Select(c => Progresso(c, agora)).ToList(),
            recentes.Select(d => Recente(d, anonimizar: true)).ToList(),
            agora);
    }

    private async Task<DashboardGestorResponse> ComporGestorAsync(CancellationToken cancellationToken)
    {
        var agora = Agora();
        var campanhas = await _store.ListarCampanhasAsync(null, cancellationToken);
        var totais = await _store.ObterTotaisAsync(new FiltroDoacoes(ApenasProcessadas: true), cancellationToken);
        var porStatus = await _store.ContarDoacoesPorStatusAsync(new FiltroDoacoes(), cancellationToken);
        var doadoresCadastrados = await _store.ContarDoadoresAsync(cancellationToken);
        var valores = await _store.ListarValoresProcessadosDesdeAsync(InicioSerie(agora), null, cancellationToken);
        var top = await _store.ListarTopDoadoresAsync(5, cancellationToken);
        var recentes = await _store.ListarDoacoesRecentesAsync(new FiltroDoacoes(), 10, cancellationToken);

        var ativas = campanhas.Where(c => c.Status == "Ativa").ToList();
        var metaAtivas = ativas.Sum(c => c.MetaFinanceira);
        var arrecadadoAtivas = ativas.Sum(c => c.ValorArrecadado);

        var indicadores = new IndicadoresGestorDto(
            totais.Total,
            totais.Quantidade,
            totais.TicketMedio,
            doadoresCadastrados,
            totais.Doadores,
            porStatus.GetValueOrDefault(StatusDoacao.Recebida),
            porStatus.GetValueOrDefault(StatusDoacao.Rejeitada),
            metaAtivas,
            arrecadadoAtivas,
            metaAtivas <= 0 ? 0 : Math.Round(arrecadadoAtivas / metaAtivas * 100, 2, MidpointRounding.AwayFromZero));

        var campanhasPorStatus = StatusCampanha
            .Select(s => new ContagemStatusDto(s, campanhas.Count(c => c.Status == s)))
            .ToList();

        return new DashboardGestorResponse(
            indicadores,
            campanhasPorStatus,
            campanhas.OrderBy(c => c.Status != "Ativa").ThenBy(c => c.DataFim).Select(c => Progresso(c, agora)).ToList(),
            SerieDiaria(valores, agora),
            top.Select(t => new DoadorRankingDto(t.Nome, t.Total, t.Quantidade)).ToList(),
            ativas
                .Where(c => c.DataFim >= agora && c.DataFim <= agora.AddDays(DiasEncerrandoEmBreve))
                .OrderBy(c => c.DataFim)
                .Select(c => Progresso(c, agora))
                .ToList(),
            recentes.Select(d => Recente(d, anonimizar: false)).ToList(),
            agora);
    }

    private async Task<DashboardDoadorResponse> ComporDoadorAsync(UsuarioAutenticado doador, CancellationToken cancellationToken)
    {
        var agora = Agora();
        var totais = await _store.ObterTotaisAsync(new FiltroDoacoes(DoadorId: doador.Id, ApenasProcessadas: true), cancellationToken);
        var porStatus = await _store.ContarDoacoesPorStatusAsync(new FiltroDoacoes(DoadorId: doador.Id), cancellationToken);
        var apoios = await _store.ListarApoiosDoDoadorAsync(doador.Id, cancellationToken);
        var historico = await _store.ListarDoacoesRecentesAsync(new FiltroDoacoes(DoadorId: doador.Id), 50, cancellationToken);
        var campanhas = await _store.ListarCampanhasAsync(null, cancellationToken);

        var porId = campanhas.ToDictionary(c => c.Id);
        var apoiadas = apoios
            .Select(a => porId.TryGetValue(a.CampanhaId, out var campanha)
                ? new CampanhaApoiadaDto(a.CampanhaId, campanha.Titulo, campanha.Status, a.Total, a.Quantidade, campanha.PercentualAtingido)
                : new CampanhaApoiadaDto(a.CampanhaId, a.Titulo, "Desconhecido", a.Total, a.Quantidade, 0))
            .ToList();

        var idsApoiados = apoios.Select(a => a.CampanhaId).ToHashSet();
        var sugestoes = campanhas
            .Where(c => c.Status == "Ativa" && c.DataFim >= agora && !idsApoiados.Contains(c.Id))
            .OrderBy(c => c.PercentualAtingido)
            .ThenBy(c => c.DataFim)
            .Take(3)
            .Select(c => Progresso(c, agora))
            .ToList();

        return new DashboardDoadorResponse(
            doador.Nome,
            totais.Total,
            totais.Quantidade,
            totais.Campanhas,
            porStatus.GetValueOrDefault(StatusDoacao.Recebida),
            totais.UltimaDoacaoEm,
            apoiadas,
            historico.Select(d => new DoacaoHistoricoDto(d.Id, d.CampanhaId, d.CampanhaTitulo, d.Valor, d.Status.ToString(), d.Motivo, d.RecebidaEm, d.ProcessadaEm)).ToList(),
            sugestoes,
            agora);
    }

    private async Task<DashboardCampanhaResponse> ComporCampanhaAsync(Guid campanhaId, CancellationToken cancellationToken)
    {
        var agora = Agora();
        var campanha = await _store.ObterCampanhaAsync(campanhaId, cancellationToken)
            ?? throw new NotFoundException("Campanha não encontrada no painel.");

        var recentes = await _store.ListarDoacoesRecentesAsync(new FiltroDoacoes(CampanhaId: campanhaId, ApenasProcessadas: true), 10, cancellationToken);
        var valores = await _store.ListarValoresProcessadosDesdeAsync(InicioSerie(agora), campanhaId, cancellationToken);

        return new DashboardCampanhaResponse(
            Progresso(campanha, agora),
            campanha.Descricao,
            recentes.Select(d => Recente(d, anonimizar: true)).ToList(),
            SerieDiaria(valores, agora),
            agora);
    }

    public static IReadOnlyList<ArrecadacaoDiariaDto> SerieDiaria(IReadOnlyList<ValorNoTempo> valores, DateTime agora)
    {
        var hoje = DateOnly.FromDateTime(agora + FusoBrasilia);
        var porDia = valores
            .GroupBy(v => DateOnly.FromDateTime(v.Momento + FusoBrasilia))
            .ToDictionary(g => g.Key, g => (Valor: g.Sum(v => v.Valor), Quantidade: g.Count()));

        return Enumerable.Range(0, DiasSerieHistorica)
            .Select(i => hoje.AddDays(i - DiasSerieHistorica + 1))
            .Select(dia => porDia.TryGetValue(dia, out var total)
                ? new ArrecadacaoDiariaDto(dia, total.Valor, total.Quantidade)
                : new ArrecadacaoDiariaDto(dia, 0, 0))
            .ToList();
    }

    private static DateTime InicioSerie(DateTime agora)
    {
        var hojeLocal = (agora + FusoBrasilia).Date;
        return DateTime.SpecifyKind(hojeLocal.AddDays(-(DiasSerieHistorica - 1)) - FusoBrasilia, DateTimeKind.Utc);
    }

    private static CampanhaProgressoDto Progresso(CampanhaResumo campanha, DateTime agora) => new(
        campanha.Id,
        campanha.Titulo,
        campanha.Status,
        campanha.MetaFinanceira,
        campanha.ValorArrecadado,
        campanha.PercentualAtingido,
        campanha.TotalDoacoes,
        campanha.DataFim,
        Math.Max(0, (int)Math.Ceiling((campanha.DataFim - agora).TotalDays)));

    private static DoacaoRecenteDto Recente(DoacaoResumo doacao, bool anonimizar) => new(
        doacao.Id,
        anonimizar ? NomePublico.Anonimizar(doacao.DoadorNome) : doacao.DoadorNome,
        doacao.Valor,
        doacao.CampanhaId,
        doacao.CampanhaTitulo,
        doacao.Status.ToString(),
        doacao.ProcessadaEm ?? doacao.RecebidaEm);

    private DateTime Agora() => _timeProvider.GetUtcNow().UtcDateTime;
}
