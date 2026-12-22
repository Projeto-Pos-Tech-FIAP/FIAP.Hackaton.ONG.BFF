using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Persistence;

public sealed class MongoIndexesInitializer : BackgroundService
{
    private readonly MongoDbContext _context;
    private readonly ILogger<MongoIndexesInitializer> _logger;

    public MongoIndexesInitializer(MongoDbContext context, ILogger<MongoIndexesInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tentativa = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _context.Doacoes.Indexes.CreateManyAsync(
                [
                    new CreateIndexModel<DoacaoResumo>(
                        Builders<DoacaoResumo>.IndexKeys.Ascending(d => d.Status).Descending(d => d.ProcessadaEm),
                        new CreateIndexOptions { Name = "ix_status_processadaEm" }),
                    new CreateIndexModel<DoacaoResumo>(
                        Builders<DoacaoResumo>.IndexKeys.Ascending(d => d.DoadorId).Descending(d => d.RecebidaEm),
                        new CreateIndexOptions { Name = "ix_doador_recebidaEm" }),
                    new CreateIndexModel<DoacaoResumo>(
                        Builders<DoacaoResumo>.IndexKeys.Ascending(d => d.CampanhaId).Descending(d => d.ProcessadaEm),
                        new CreateIndexOptions { Name = "ix_campanha_processadaEm" })
                ], stoppingToken);

                await _context.Campanhas.Indexes.CreateOneAsync(
                    new CreateIndexModel<CampanhaResumo>(
                        Builders<CampanhaResumo>.IndexKeys.Ascending(c => c.Status).Ascending(c => c.DataFim),
                        new CreateIndexOptions { Name = "ix_status_dataFim" }),
                    cancellationToken: stoppingToken);

                _logger.LogInformation("Índices do read model garantidos no MongoDB");
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                tentativa++;
                var espera = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, Math.Min(tentativa, 5))));
                _logger.LogWarning(ex, "Falha ao criar índices do MongoDB (tentativa {Tentativa}). Nova tentativa em {Espera}", tentativa, espera);
                await Task.Delay(espera, stoppingToken);
            }
        }
    }
}
