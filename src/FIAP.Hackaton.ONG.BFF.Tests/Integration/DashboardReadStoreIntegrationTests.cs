using FIAP.Hackaton.ONG.BFF.Domain.Events;
using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.BFF.Tests.Integration;

[Collection(MongoCollection.Nome)]
public class DashboardReadStoreIntegrationTests
{
    private static readonly DateTime Base = new(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);

    private readonly MongoFixture _mongo;

    public DashboardReadStoreIntegrationTests(MongoFixture mongo)
    {
        _mongo = mongo;
    }

    private (DashboardReadStore Store, MongoDbContext Contexto) NovoStore()
    {
        var contexto = _mongo.NovoContexto();
        return (new DashboardReadStore(contexto, NullLogger<DashboardReadStore>.Instance), contexto);
    }

    private static CampanhaCriadaEvent CampanhaCriada(Guid id, string titulo, DateTime ocorridoEm) => new()
    {
        CampanhaId = id,
        Titulo = titulo,
        Descricao = "Descrição",
        DataInicio = Base,
        DataFim = Base.AddDays(30),
        MetaFinanceira = 1000m,
        Status = "Ativa",
        OcorridoEm = ocorridoEm
    };

    private static DoacaoProcessadaEvent Processada(Guid campanhaId, string doadorId, string doadorNome, decimal valor, decimal arrecadado, int total, DateTime quando, Guid? doacaoId = null) => new()
    {
        DoacaoId = doacaoId ?? Guid.NewGuid(),
        CampanhaId = campanhaId,
        CampanhaTitulo = "Natal",
        DoadorId = doadorId,
        DoadorNome = doadorNome,
        Valor = valor,
        RecebidaEm = quando.AddSeconds(-1),
        ProcessadaEm = quando,
        ValorArrecadadoCampanha = arrecadado,
        MetaFinanceira = 1000m,
        TotalDoacoesCampanha = total
    };

    private static DoacaoRecebidaEvent Recebida(Guid doacaoId, Guid campanhaId, string doadorId, decimal valor) => new()
    {
        DoacaoId = doacaoId,
        CampanhaId = campanhaId,
        CampanhaTitulo = "Natal",
        DoadorId = doadorId,
        DoadorNome = "Ana Lima",
        DoadorEmail = "ana@email.com",
        Valor = valor,
        RecebidaEm = Base
    };

    [SkippableFact]
    public async Task EventoDeCampanhaMaisAntigo_NaoDeveSobrescreverOReadModel()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (store, _) = NovoStore();
        var id = Guid.NewGuid();

        await store.ProjetarCampanhaAsync(CampanhaCriada(id, "Natal", Base), CancellationToken.None);
        await store.ProjetarCampanhaAsync(new CampanhaAtualizadaEvent
        {
            CampanhaId = id, Titulo = "Natal 2026", Descricao = "Nova", DataInicio = Base, DataFim = Base.AddDays(30),
            MetaFinanceira = 2000m, Status = "Cancelada", OcorridoEm = Base.AddMinutes(10)
        }, CancellationToken.None);
        await store.ProjetarCampanhaAsync(CampanhaCriada(id, "Natal", Base.AddMinutes(5)), CancellationToken.None);

        var campanha = await store.ObterCampanhaAsync(id, CancellationToken.None);
        campanha!.Titulo.Should().Be("Natal 2026");
        campanha.Status.Should().Be("Cancelada");
        campanha.MetaFinanceira.Should().Be(2000m);
    }

    [SkippableFact]
    public async Task DoacaoRecebidaDepoisDaProcessada_NaoDeveVoltarParaEmProcessamento()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (store, contexto) = NovoStore();
        var campanhaId = Guid.NewGuid();
        var doacaoId = Guid.NewGuid();

        await store.ProjetarDoacaoProcessadaAsync(Processada(campanhaId, "d-1", "Ana Lima", 50m, 50m, 1, Base, doacaoId), CancellationToken.None);
        await store.ProjetarDoacaoRecebidaAsync(Recebida(doacaoId, campanhaId, "d-1", 50m), CancellationToken.None);
        await store.ProjetarDoacaoProcessadaAsync(Processada(campanhaId, "d-1", "Ana Lima", 50m, 50m, 1, Base, doacaoId), CancellationToken.None);

        var doacoes = await contexto.Doacoes.Find(d => d.Id == doacaoId).ToListAsync();
        doacoes.Should().ContainSingle();
        doacoes[0].Status.Should().Be(StatusDoacao.Processada);
    }

    [SkippableFact]
    public async Task ValorArrecadadoDaCampanha_DeveUsarOMaiorValorMesmoComEventosForaDeOrdem()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (store, _) = NovoStore();
        var campanhaId = Guid.NewGuid();
        await store.ProjetarCampanhaAsync(CampanhaCriada(campanhaId, "Natal", Base), CancellationToken.None);

        await store.ProjetarDoacaoProcessadaAsync(Processada(campanhaId, "d-1", "Ana", 100m, 300m, 3, Base), CancellationToken.None);
        await store.ProjetarDoacaoProcessadaAsync(Processada(campanhaId, "d-2", "Bia", 100m, 200m, 2, Base), CancellationToken.None);

        var campanha = await store.ObterCampanhaAsync(campanhaId, CancellationToken.None);
        campanha!.ValorArrecadado.Should().Be(300m);
        campanha.TotalDoacoes.Should().Be(3);
        campanha.PercentualAtingido.Should().Be(30m);
    }

    [SkippableFact]
    public async Task Agregacoes_DevemCalcularTotaisStatusRankingEApoios()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (store, _) = NovoStore();
        var natal = Guid.NewGuid();
        var inverno = Guid.NewGuid();

        await store.ProjetarDoacaoProcessadaAsync(Processada(natal, "d-1", "Ana Lima", 100m, 100m, 1, Base), CancellationToken.None);
        await store.ProjetarDoacaoProcessadaAsync(Processada(natal, "d-1", "Ana Lima", 50m, 150m, 2, Base.AddHours(1)), CancellationToken.None);
        await store.ProjetarDoacaoProcessadaAsync(Processada(inverno, "d-2", "Bruno Costa", 300m, 300m, 1, Base.AddHours(2)), CancellationToken.None);
        await store.ProjetarDoacaoRecebidaAsync(Recebida(Guid.NewGuid(), natal, "d-3", 20m), CancellationToken.None);
        await store.ProjetarDoacaoRejeitadaAsync(new DoacaoRejeitadaEvent
        {
            DoacaoId = Guid.NewGuid(), CampanhaId = inverno, CampanhaTitulo = "Inverno", DoadorId = "d-2", DoadorNome = "Bruno Costa",
            Valor = 10m, Motivo = "Campanha cancelada", RecebidaEm = Base, RejeitadaEm = Base
        }, CancellationToken.None);

        var totais = await store.ObterTotaisAsync(new FiltroDoacoes(ApenasProcessadas: true), CancellationToken.None);
        totais.Total.Should().Be(450m);
        totais.Quantidade.Should().Be(3);
        totais.Doadores.Should().Be(2);
        totais.Campanhas.Should().Be(2);
        totais.TicketMedio.Should().Be(150m);
        totais.UltimaDoacaoEm.Should().Be(Base.AddHours(2));

        var porStatus = await store.ContarDoacoesPorStatusAsync(new FiltroDoacoes(), CancellationToken.None);
        porStatus.Should().BeEquivalentTo(new Dictionary<StatusDoacao, int>
        {
            [StatusDoacao.Processada] = 3,
            [StatusDoacao.Recebida] = 1,
            [StatusDoacao.Rejeitada] = 1
        });

        var ranking = await store.ListarTopDoadoresAsync(5, CancellationToken.None);
        ranking.Select(r => (r.Nome, r.Total, r.Quantidade)).Should().Equal(("Bruno Costa", 300m, 1), ("Ana Lima", 150m, 2));

        var apoios = await store.ListarApoiosDoDoadorAsync("d-1", CancellationToken.None);
        apoios.Should().ContainSingle().Which.Should().Be(new ApoioCampanha(natal, "Natal", 150m, 2));

        var doDoador = await store.ObterTotaisAsync(new FiltroDoacoes(DoadorId: "d-1", ApenasProcessadas: true), CancellationToken.None);
        doDoador.Total.Should().Be(150m);
        doDoador.Campanhas.Should().Be(1);
    }

    [SkippableFact]
    public async Task ConsultasSemDados_DevemRetornarVazio()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (store, _) = NovoStore();

        (await store.ObterTotaisAsync(new FiltroDoacoes(ApenasProcessadas: true), CancellationToken.None)).Should().Be(TotaisDoacoes.Vazio);
        (await store.ContarDoacoesPorStatusAsync(new FiltroDoacoes(), CancellationToken.None)).Should().BeEmpty();
        (await store.ListarTopDoadoresAsync(5, CancellationToken.None)).Should().BeEmpty();
        (await store.ContarDoadoresAsync(CancellationToken.None)).Should().Be(0);
    }

    [SkippableFact]
    public async Task ValoresProcessadosDesde_DeveFiltrarPorDataECampanha()
    {
        Skip.IfNot(_mongo.Disponivel, _mongo.MotivoIndisponivel);
        var (store, _) = NovoStore();
        var natal = Guid.NewGuid();

        await store.ProjetarDoacaoProcessadaAsync(Processada(natal, "d-1", "Ana", 10m, 10m, 1, Base.AddDays(-40)), CancellationToken.None);
        await store.ProjetarDoacaoProcessadaAsync(Processada(natal, "d-1", "Ana", 20m, 30m, 2, Base), CancellationToken.None);
        await store.ProjetarDoacaoProcessadaAsync(Processada(Guid.NewGuid(), "d-2", "Bia", 99m, 99m, 1, Base), CancellationToken.None);

        var valores = await store.ListarValoresProcessadosDesdeAsync(Base.AddDays(-30), natal, CancellationToken.None);

        valores.Should().ContainSingle().Which.Valor.Should().Be(20m);
    }
}
