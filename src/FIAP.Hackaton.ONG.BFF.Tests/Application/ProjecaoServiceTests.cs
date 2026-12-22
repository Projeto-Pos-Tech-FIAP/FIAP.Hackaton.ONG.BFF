using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Application.Services;
using FIAP.Hackaton.ONG.BFF.Domain.Events;
using FIAP.Hackaton.ONG.BFF.Domain.Interfaces;
using FIAP.Hackaton.ONG.BFF.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FIAP.Hackaton.ONG.BFF.Tests.Application;

public class ProjecaoServiceTests
{
    private static readonly Guid CampanhaId = Guid.NewGuid();

    private readonly Mock<IDashboardProjectionStore> _store = new();
    private readonly Mock<IDashboardCache> _cache = new();
    private readonly Mock<IBffMetrics> _metrics = new();
    private readonly ProjecaoService _service;
    private IReadOnlyCollection<string> _invalidadas = [];

    public ProjecaoServiceTests()
    {
        _cache
            .Setup(c => c.RemoverAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyCollection<string>, CancellationToken>((chaves, _) => _invalidadas = chaves)
            .Returns(Task.CompletedTask);

        _service = new ProjecaoService(_store.Object, _cache.Object, _metrics.Object, NullLogger<ProjecaoService>.Instance);
    }

    [Fact]
    public async Task Campanha_DeveProjetarEInvalidarDashboardsPublicoGestorECampanha()
    {
        var evento = new CampanhaCriadaEvent
        {
            CampanhaId = CampanhaId,
            Titulo = "Natal",
            Descricao = "Brinquedos",
            DataInicio = Dados.Agora,
            DataFim = Dados.Agora.AddDays(10),
            MetaFinanceira = 1000,
            Status = "Ativa"
        };

        await _service.ProjetarAsync(evento, CancellationToken.None);

        _store.Verify(s => s.ProjetarCampanhaAsync(evento, It.IsAny<CancellationToken>()), Times.Once);
        _invalidadas.Should().BeEquivalentTo(CacheKeys.Publico, CacheKeys.Gestor, CacheKeys.Campanha(CampanhaId));
        _metrics.Verify(m => m.Projecao(nameof(CampanhaCriadaEvent)), Times.Once);
    }

    [Fact]
    public async Task DoacaoProcessada_DeveInvalidarInclusiveODashboardDoDoador()
    {
        var evento = new DoacaoProcessadaEvent
        {
            DoacaoId = Guid.NewGuid(),
            CampanhaId = CampanhaId,
            CampanhaTitulo = "Natal",
            DoadorId = "d-9",
            DoadorNome = "Ana",
            Valor = 10,
            RecebidaEm = Dados.Agora,
            ProcessadaEm = Dados.Agora,
            ValorArrecadadoCampanha = 110,
            MetaFinanceira = 1000,
            TotalDoacoesCampanha = 3
        };

        await _service.ProjetarAsync(evento, CancellationToken.None);

        _store.Verify(s => s.ProjetarDoacaoProcessadaAsync(evento, It.IsAny<CancellationToken>()), Times.Once);
        _invalidadas.Should().BeEquivalentTo(CacheKeys.Publico, CacheKeys.Gestor, CacheKeys.Doador("d-9"), CacheKeys.Campanha(CampanhaId));
    }

    [Fact]
    public async Task DoacaoRecebida_DeveInvalidarGestorEDoador()
    {
        var evento = new DoacaoRecebidaEvent
        {
            DoacaoId = Guid.NewGuid(),
            CampanhaId = CampanhaId,
            CampanhaTitulo = "Natal",
            DoadorId = "d-3",
            DoadorNome = "Ana",
            DoadorEmail = "ana@email.com",
            Valor = 10,
            RecebidaEm = Dados.Agora
        };

        await _service.ProjetarAsync(evento, CancellationToken.None);

        _store.Verify(s => s.ProjetarDoacaoRecebidaAsync(evento, It.IsAny<CancellationToken>()), Times.Once);
        _invalidadas.Should().BeEquivalentTo(CacheKeys.Gestor, CacheKeys.Doador("d-3"));
    }

    [Fact]
    public async Task DoadorCadastrado_DeveInvalidarApenasGestor()
    {
        var evento = new DoadorCadastradoEvent { DoadorId = "d-1", NomeCompleto = "Ana Lima", Email = "ana@email.com", CadastradoEm = Dados.Agora };

        await _service.ProjetarAsync(evento, CancellationToken.None);

        _store.Verify(s => s.ProjetarDoadorAsync(evento, It.IsAny<CancellationToken>()), Times.Once);
        _invalidadas.Should().BeEquivalentTo(CacheKeys.Gestor);
    }

    [Fact]
    public async Task FalhaNoStore_NaoDeveInvalidarCache()
    {
        _store
            .Setup(s => s.ProjetarDoadorAsync(It.IsAny<DoadorCadastradoEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException());

        var acao = () => _service.ProjetarAsync(
            new DoadorCadastradoEvent { DoadorId = "d", NomeCompleto = "A B", Email = "a@b.com", CadastradoEm = Dados.Agora },
            CancellationToken.None);

        await acao.Should().ThrowAsync<TimeoutException>();
        _cache.Verify(c => c.RemoverAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
