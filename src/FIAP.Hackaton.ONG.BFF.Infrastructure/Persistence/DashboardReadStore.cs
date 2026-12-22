using System.Linq.Expressions;
using FIAP.Hackaton.ONG.BFF.Domain.Events;
using FIAP.Hackaton.ONG.BFF.Domain.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Persistence;

public sealed class DashboardReadStore : IDashboardProjectionStore, IDashboardQueryStore
{
    private static readonly UpdateOptions Upsert = new() { IsUpsert = true };

    private readonly IMongoCollection<CampanhaResumo> _campanhas;
    private readonly IMongoCollection<DoacaoResumo> _doacoes;
    private readonly IMongoCollection<DoadorResumo> _doadores;
    private readonly ILogger<DashboardReadStore> _logger;

    public DashboardReadStore(MongoDbContext context, ILogger<DashboardReadStore> logger)
    {
        _campanhas = context.Campanhas;
        _doacoes = context.Doacoes;
        _doadores = context.Doadores;
        _logger = logger;
    }

    public async Task ProjetarCampanhaAsync(CampanhaSnapshotEvent evento, CancellationToken cancellationToken)
    {
        var filtro = Builders<CampanhaResumo>.Filter.And(
            Builders<CampanhaResumo>.Filter.Eq(c => c.Id, evento.CampanhaId),
            Builders<CampanhaResumo>.Filter.Or(
                Builders<CampanhaResumo>.Filter.Eq(c => c.UltimoEventoEm, null),
                Builders<CampanhaResumo>.Filter.Lt(c => c.UltimoEventoEm, evento.OcorridoEm)));

        var atualizacao = Builders<CampanhaResumo>.Update
            .Set(c => c.Titulo, evento.Titulo)
            .Set(c => c.Descricao, evento.Descricao)
            .Set(c => c.Status, evento.Status)
            .Set(c => c.MetaFinanceira, evento.MetaFinanceira)
            .Set(c => c.DataInicio, evento.DataInicio)
            .Set(c => c.DataFim, evento.DataFim)
            .Set(c => c.UltimoEventoEm, evento.OcorridoEm)
            .SetOnInsert(c => c.ValorArrecadado, 0m)
            .SetOnInsert(c => c.TotalDoacoes, 0);

        try
        {
            await _campanhas.UpdateOneAsync(filtro, atualizacao, Upsert, cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            _logger.LogInformation("Evento de campanha {CampanhaId} mais antigo que o read model; ignorado", evento.CampanhaId);
        }
    }

    public Task ProjetarDoadorAsync(DoadorCadastradoEvent evento, CancellationToken cancellationToken) =>
        _doadores.UpdateOneAsync(
            d => d.Id == evento.DoadorId,
            Builders<DoadorResumo>.Update
                .Set(d => d.NomeCompleto, evento.NomeCompleto)
                .Set(d => d.Email, evento.Email)
                .Set(d => d.CadastradoEm, evento.CadastradoEm),
            Upsert,
            cancellationToken);

    public Task ProjetarDoacaoRecebidaAsync(DoacaoRecebidaEvent evento, CancellationToken cancellationToken) =>
        _doacoes.UpdateOneAsync(
            d => d.Id == evento.DoacaoId,
            Builders<DoacaoResumo>.Update
                .SetOnInsert(d => d.CampanhaId, evento.CampanhaId)
                .SetOnInsert(d => d.CampanhaTitulo, evento.CampanhaTitulo)
                .SetOnInsert(d => d.DoadorId, evento.DoadorId)
                .SetOnInsert(d => d.DoadorNome, evento.DoadorNome)
                .SetOnInsert(d => d.Valor, evento.Valor)
                .SetOnInsert(d => d.Status, StatusDoacao.Recebida)
                .SetOnInsert(d => d.RecebidaEm, evento.RecebidaEm),
            Upsert,
            cancellationToken);

    public async Task ProjetarDoacaoProcessadaAsync(DoacaoProcessadaEvent evento, CancellationToken cancellationToken)
    {
        await _doacoes.UpdateOneAsync(
            d => d.Id == evento.DoacaoId,
            Builders<DoacaoResumo>.Update
                .Set(d => d.CampanhaId, evento.CampanhaId)
                .Set(d => d.CampanhaTitulo, evento.CampanhaTitulo)
                .Set(d => d.DoadorId, evento.DoadorId)
                .Set(d => d.DoadorNome, evento.DoadorNome)
                .Set(d => d.Valor, evento.Valor)
                .Set(d => d.Status, StatusDoacao.Processada)
                .Set(d => d.ProcessadaEm, evento.ProcessadaEm)
                .Set(d => d.Motivo, null)
                .SetOnInsert(d => d.RecebidaEm, evento.RecebidaEm),
            Upsert,
            cancellationToken);

        await _campanhas.UpdateOneAsync(
            c => c.Id == evento.CampanhaId,
            Builders<CampanhaResumo>.Update
                .Max(c => c.ValorArrecadado, evento.ValorArrecadadoCampanha)
                .Max(c => c.TotalDoacoes, evento.TotalDoacoesCampanha)
                .SetOnInsert(c => c.Titulo, evento.CampanhaTitulo)
                .SetOnInsert(c => c.MetaFinanceira, evento.MetaFinanceira)
                .SetOnInsert(c => c.Status, "Ativa"),
            Upsert,
            cancellationToken);
    }

    public Task ProjetarDoacaoRejeitadaAsync(DoacaoRejeitadaEvent evento, CancellationToken cancellationToken) =>
        _doacoes.UpdateOneAsync(
            d => d.Id == evento.DoacaoId,
            Builders<DoacaoResumo>.Update
                .Set(d => d.CampanhaId, evento.CampanhaId)
                .Set(d => d.CampanhaTitulo, evento.CampanhaTitulo)
                .Set(d => d.DoadorId, evento.DoadorId)
                .Set(d => d.DoadorNome, evento.DoadorNome)
                .Set(d => d.Valor, evento.Valor)
                .Set(d => d.Status, StatusDoacao.Rejeitada)
                .Set(d => d.Motivo, evento.Motivo)
                .Set(d => d.ProcessadaEm, evento.RejeitadaEm)
                .SetOnInsert(d => d.RecebidaEm, evento.RecebidaEm),
            Upsert,
            cancellationToken);

    public async Task<IReadOnlyList<CampanhaResumo>> ListarCampanhasAsync(string? status, CancellationToken cancellationToken)
    {
        var filtro = status is null
            ? Builders<CampanhaResumo>.Filter.Empty
            : Builders<CampanhaResumo>.Filter.Eq(c => c.Status, status);

        return await _campanhas.Find(filtro).SortBy(c => c.DataFim).ToListAsync(cancellationToken);
    }

    public async Task<CampanhaResumo?> ObterCampanhaAsync(Guid id, CancellationToken cancellationToken) =>
        await _campanhas.Find(c => c.Id == id).FirstOrDefaultAsync(cancellationToken);

    public async Task<TotaisDoacoes> ObterTotaisAsync(FiltroDoacoes filtro, CancellationToken cancellationToken)
    {
        var match = Filtrar(filtro);

        var totais = await _doacoes.Aggregate()
            .Match(match)
            .Group(d => 1, g => new
            {
                Total = g.Sum(x => x.Valor),
                Quantidade = g.Count(),
                Ultima = g.Max(x => x.ProcessadaEm)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (totais is null)
            return TotaisDoacoes.Vazio;

        var doadores = await ContarDistintosAsync(match, d => d.DoadorId, cancellationToken);
        var campanhas = await ContarDistintosAsync(match, d => d.CampanhaId, cancellationToken);

        return new TotaisDoacoes(totais.Total, totais.Quantidade, doadores, campanhas, totais.Ultima);
    }

    public async Task<IReadOnlyDictionary<StatusDoacao, int>> ContarDoacoesPorStatusAsync(FiltroDoacoes filtro, CancellationToken cancellationToken)
    {
        var grupos = await _doacoes.Aggregate()
            .Match(Filtrar(filtro))
            .Group(d => d.Status, g => new { Status = g.Key, Quantidade = g.Count() })
            .ToListAsync(cancellationToken);

        return grupos.ToDictionary(g => g.Status, g => g.Quantidade);
    }

    public async Task<IReadOnlyList<DoacaoResumo>> ListarDoacoesRecentesAsync(FiltroDoacoes filtro, int limite, CancellationToken cancellationToken)
    {
        var consulta = _doacoes.Find(Filtrar(filtro));
        var ordenada = filtro.ApenasProcessadas
            ? consulta.SortByDescending(d => d.ProcessadaEm)
            : consulta.SortByDescending(d => d.RecebidaEm);

        return await ordenada.Limit(limite).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ValorNoTempo>> ListarValoresProcessadosDesdeAsync(DateTime desde, Guid? campanhaId, CancellationToken cancellationToken)
    {
        var filtro = Filtrar(new FiltroDoacoes(CampanhaId: campanhaId, ApenasProcessadas: true))
            & Builders<DoacaoResumo>.Filter.Gte(d => d.ProcessadaEm, desde);

        var valores = await _doacoes
            .Find(filtro)
            .Project(d => new { d.ProcessadaEm, d.Valor })
            .ToListAsync(cancellationToken);

        return valores
            .Where(v => v.ProcessadaEm.HasValue)
            .Select(v => new ValorNoTempo(v.ProcessadaEm!.Value, v.Valor))
            .ToList();
    }

    public async Task<IReadOnlyList<DoadorRanking>> ListarTopDoadoresAsync(int limite, CancellationToken cancellationToken)
    {
        var ranking = await _doacoes.Aggregate()
            .Match(Filtrar(new FiltroDoacoes(ApenasProcessadas: true)))
            .Group(d => d.DoadorId, g => new
            {
                DoadorId = g.Key,
                Nome = g.First().DoadorNome,
                Total = g.Sum(x => x.Valor),
                Quantidade = g.Count()
            })
            .SortByDescending(r => r.Total)
            .Limit(limite)
            .ToListAsync(cancellationToken);

        return ranking.Select(r => new DoadorRanking(r.DoadorId, r.Nome, r.Total, r.Quantidade)).ToList();
    }

    public async Task<IReadOnlyList<ApoioCampanha>> ListarApoiosDoDoadorAsync(string doadorId, CancellationToken cancellationToken)
    {
        var apoios = await _doacoes.Aggregate()
            .Match(Filtrar(new FiltroDoacoes(DoadorId: doadorId, ApenasProcessadas: true)))
            .Group(d => d.CampanhaId, g => new
            {
                CampanhaId = g.Key,
                Titulo = g.First().CampanhaTitulo,
                Total = g.Sum(x => x.Valor),
                Quantidade = g.Count()
            })
            .SortByDescending(a => a.Total)
            .ToListAsync(cancellationToken);

        return apoios.Select(a => new ApoioCampanha(a.CampanhaId, a.Titulo, a.Total, a.Quantidade)).ToList();
    }

    public Task<long> ContarDoadoresAsync(CancellationToken cancellationToken) =>
        _doadores.CountDocumentsAsync(Builders<DoadorResumo>.Filter.Empty, cancellationToken: cancellationToken);

    private async Task<int> ContarDistintosAsync<TChave>(
        FilterDefinition<DoacaoResumo> match,
        Expression<Func<DoacaoResumo, TChave>> chave,
        CancellationToken cancellationToken)
    {
        var resultado = await _doacoes.Aggregate()
            .Match(match)
            .Group(chave, g => new { g.Key })
            .Count()
            .FirstOrDefaultAsync(cancellationToken);

        return (int)(resultado?.Count ?? 0);
    }

    private static FilterDefinition<DoacaoResumo> Filtrar(FiltroDoacoes filtro)
    {
        var builder = Builders<DoacaoResumo>.Filter;
        var definicao = builder.Empty;

        if (filtro.ApenasProcessadas)
            definicao &= builder.Eq(d => d.Status, StatusDoacao.Processada);

        if (filtro.DoadorId is not null)
            definicao &= builder.Eq(d => d.DoadorId, filtro.DoadorId);

        if (filtro.CampanhaId is not null)
            definicao &= builder.Eq(d => d.CampanhaId, filtro.CampanhaId.Value);

        return definicao;
    }
}
