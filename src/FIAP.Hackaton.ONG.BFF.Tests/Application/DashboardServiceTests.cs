using FIAP.Hackaton.ONG.BFF.Application.DTOs;
using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Application.Services;
using FIAP.Hackaton.ONG.BFF.Domain.Exceptions;
using FIAP.Hackaton.ONG.BFF.Domain.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;
using FIAP.Hackaton.ONG.BFF.Tests.Support;
using FluentAssertions;
using Moq;

namespace FIAP.Hackaton.ONG.BFF.Tests.Application;

public class DashboardServiceTests
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);

    private readonly Mock<IDashboardQueryStore> _store = new();
    private readonly Mock<IDashboardCache> _cache = new();
    private readonly Mock<IBffMetrics> _metrics = new();
    private readonly DashboardService _service;

    public DashboardServiceTests()
    {
        _store.Setup(s => s.ObterTotaisAsync(It.IsAny<FiltroDoacoes>(), It.IsAny<CancellationToken>())).ReturnsAsync(TotaisDoacoes.Vazio);
        _store.Setup(s => s.ContarDoacoesPorStatusAsync(It.IsAny<FiltroDoacoes>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<StatusDoacao, int>());
        _store.Setup(s => s.ListarCampanhasAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _store.Setup(s => s.ListarDoacoesRecentesAsync(It.IsAny<FiltroDoacoes>(), It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _store.Setup(s => s.ListarValoresProcessadosDesdeAsync(It.IsAny<DateTime>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _store.Setup(s => s.ListarTopDoadoresAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _store.Setup(s => s.ListarApoiosDoDoadorAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        _service = new DashboardService(_store.Object, _cache.Object, _metrics.Object, new FixedTimeProvider(Dados.Agora), new DashboardCacheOptions(Ttl));
    }

    [Fact]
    public async Task ObterPublicoAsync_CacheHit_NaoDeveConsultarOReadModel()
    {
        var emCache = new DashboardPublicoResponse(10, 1, 1, 1, [], [], Dados.Agora);
        _cache.Setup(c => c.ObterAsync<DashboardPublicoResponse>(CacheKeys.Publico, It.IsAny<CancellationToken>())).ReturnsAsync(emCache);

        var resultado = await _service.ObterPublicoAsync(CancellationToken.None);

        resultado.Should().BeSameAs(emCache);
        _store.VerifyNoOtherCalls();
        _metrics.Verify(m => m.Cache("publico", true), Times.Once);
    }

    [Fact]
    public async Task ObterPublicoAsync_CacheMiss_DeveComporDoReadModelEGravarComTtl()
    {
        var terminaDepois = Dados.Campanha("Inverno", diasParaFim: 40, meta: 2000, arrecadado: 500);
        var terminaAntes = Dados.Campanha("Natal", diasParaFim: 3, meta: 1000, arrecadado: 250);
        _store.Setup(s => s.ListarCampanhasAsync("Ativa", It.IsAny<CancellationToken>())).ReturnsAsync([terminaDepois, terminaAntes]);
        _store.Setup(s => s.ObterTotaisAsync(It.Is<FiltroDoacoes>(f => f.ApenasProcessadas && f.DoadorId == null), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TotaisDoacoes(750m, 3, 2, 2, Dados.Agora));
        _store.Setup(s => s.ListarDoacoesRecentesAsync(It.IsAny<FiltroDoacoes>(), 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Dados.Doacao("Maria Aparecida Souza", 100m)]);

        var resultado = await _service.ObterPublicoAsync(CancellationToken.None);

        resultado.TotalArrecadado.Should().Be(750m);
        resultado.TotalDoacoes.Should().Be(3);
        resultado.DoadoresQueContribuiram.Should().Be(2);
        resultado.CampanhasAtivas.Should().Be(2);
        resultado.Campanhas.Select(c => c.Titulo).Should().Equal("Natal", "Inverno");
        resultado.Campanhas[0].PercentualAtingido.Should().Be(25);
        resultado.Campanhas[0].DiasRestantes.Should().Be(3);
        resultado.UltimasDoacoes.Single().Doador.Should().Be("Maria S.");
        _cache.Verify(c => c.GravarAsync(CacheKeys.Publico, resultado, Ttl, It.IsAny<CancellationToken>()), Times.Once);
        _metrics.Verify(m => m.Cache("publico", false), Times.Once);
    }

    [Fact]
    public async Task ObterGestorAsync_DeveConsolidarIndicadoresEStatus()
    {
        var ativa = Dados.Campanha("Natal", meta: 1000, arrecadado: 400, diasParaFim: 5);
        var ativa2 = Dados.Campanha("Inverno", meta: 3000, arrecadado: 600, diasParaFim: 60);
        var cancelada = Dados.Campanha("Reforma", status: "Cancelada");
        _store.Setup(s => s.ListarCampanhasAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync([ativa, ativa2, cancelada]);
        _store.Setup(s => s.ObterTotaisAsync(It.IsAny<FiltroDoacoes>(), It.IsAny<CancellationToken>())).ReturnsAsync(new TotaisDoacoes(1000m, 4, 3, 2, Dados.Agora));
        _store.Setup(s => s.ContarDoacoesPorStatusAsync(It.IsAny<FiltroDoacoes>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<StatusDoacao, int> { [StatusDoacao.Processada] = 4, [StatusDoacao.Recebida] = 2, [StatusDoacao.Rejeitada] = 1 });
        _store.Setup(s => s.ContarDoadoresAsync(It.IsAny<CancellationToken>())).ReturnsAsync(10);
        _store.Setup(s => s.ListarTopDoadoresAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync([new DoadorRanking("d-1", "Maria Souza", 600m, 2)]);

        var resultado = await _service.ObterGestorAsync(CancellationToken.None);

        resultado.Indicadores.TotalArrecadado.Should().Be(1000m);
        resultado.Indicadores.TicketMedio.Should().Be(250m);
        resultado.Indicadores.DoadoresCadastrados.Should().Be(10);
        resultado.Indicadores.DoacoesPendentes.Should().Be(2);
        resultado.Indicadores.DoacoesRejeitadas.Should().Be(1);
        resultado.Indicadores.MetaTotalCampanhasAtivas.Should().Be(4000m);
        resultado.Indicadores.PercentualMetaCampanhasAtivas.Should().Be(25m);
        resultado.CampanhasPorStatus.Should().BeEquivalentTo(new[]
        {
            new ContagemStatusDto("Ativa", 2),
            new ContagemStatusDto("Concluida", 0),
            new ContagemStatusDto("Cancelada", 1)
        });
        resultado.EncerrandoEmBreve.Select(c => c.Titulo).Should().Equal("Natal");
        resultado.TopDoadores.Single().Nome.Should().Be("Maria Souza");
        resultado.ArrecadacaoUltimos30Dias.Should().HaveCount(DashboardService.DiasSerieHistorica);
    }

    [Fact]
    public async Task ObterDoadorAsync_DeveSugerirApenasCampanhasAtivasAindaNaoApoiadas()
    {
        var apoiada = Dados.Campanha("Natal", arrecadado: 900);
        var semApoio1 = Dados.Campanha("Inverno", arrecadado: 100);
        var semApoio2 = Dados.Campanha("Escola", arrecadado: 50);
        var cancelada = Dados.Campanha("Reforma", status: "Cancelada");
        _store.Setup(s => s.ListarCampanhasAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync([apoiada, semApoio1, semApoio2, cancelada]);
        _store.Setup(s => s.ListarApoiosDoDoadorAsync("d-7", It.IsAny<CancellationToken>())).ReturnsAsync([new ApoioCampanha(apoiada.Id, "Natal", 150m, 2)]);
        _store.Setup(s => s.ObterTotaisAsync(It.Is<FiltroDoacoes>(f => f.DoadorId == "d-7"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TotaisDoacoes(150m, 2, 1, 1, Dados.Agora));
        _store.Setup(s => s.ContarDoacoesPorStatusAsync(It.Is<FiltroDoacoes>(f => f.DoadorId == "d-7"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<StatusDoacao, int> { [StatusDoacao.Recebida] = 1 });
        _store.Setup(s => s.ListarDoacoesRecentesAsync(It.Is<FiltroDoacoes>(f => f.DoadorId == "d-7"), 50, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Dados.Doacao("Ana", 50, StatusDoacao.Recebida, apoiada.Id, "d-7")]);

        var resultado = await _service.ObterDoadorAsync(new UsuarioAutenticado("d-7", "Ana Lima", "ana@email.com"), CancellationToken.None);

        resultado.Nome.Should().Be("Ana Lima");
        resultado.TotalDoado.Should().Be(150m);
        resultado.DoacoesPendentes.Should().Be(1);
        resultado.CampanhasApoiadas.Single().MeuTotal.Should().Be(150m);
        resultado.CampanhasApoiadas.Single().PercentualAtingido.Should().Be(90m);
        resultado.Historico.Single().Status.Should().Be("Recebida");
        resultado.Sugestoes.Select(s => s.Titulo).Should().Equal("Escola", "Inverno");
        _cache.Verify(c => c.GravarAsync(CacheKeys.Doador("d-7"), It.IsAny<DashboardDoadorResponse>(), Ttl, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObterCampanhaAsync_Inexistente_DeveLancarNotFound()
    {
        _store.Setup(s => s.ObterCampanhaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((CampanhaResumo?)null);

        var acao = () => _service.ObterCampanhaAsync(Guid.NewGuid(), CancellationToken.None);

        await acao.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public void SerieDiaria_DeveAgruparPeloDiaDeBrasiliaEPreencherDiasSemDoacao()
    {
        var agora = new DateTime(2026, 12, 22, 2, 0, 0, DateTimeKind.Utc);
        var valores = new[]
        {
            new ValorNoTempo(new DateTime(2026, 12, 22, 1, 0, 0, DateTimeKind.Utc), 100m),
            new ValorNoTempo(new DateTime(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc), 50m),
            new ValorNoTempo(new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc), 30m)
        };

        var serie = DashboardService.SerieDiaria(valores, agora);

        serie.Should().HaveCount(DashboardService.DiasSerieHistorica);
        serie[^1].Dia.Should().Be(new DateOnly(2026, 12, 21));
        serie[^1].Valor.Should().Be(150m);
        serie[^1].Quantidade.Should().Be(2);
        serie[^2].Valor.Should().Be(30m);
        serie[0].Valor.Should().Be(0);
    }

    [Theory]
    [InlineData("Maria Aparecida Souza", "Maria S.")]
    [InlineData("joão silva", "joão S.")]
    [InlineData("Pedro", "Pedro")]
    [InlineData("pessoa@email.com", "Doador anônimo")]
    [InlineData("", "Doador anônimo")]
    public void NomePublico_DeveAnonimizarSobrenome(string nome, string esperado)
    {
        NomePublico.Anonimizar(nome).Should().Be(esperado);
    }
}
