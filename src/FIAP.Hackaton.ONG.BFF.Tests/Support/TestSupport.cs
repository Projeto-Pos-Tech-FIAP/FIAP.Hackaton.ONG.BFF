using FIAP.Hackaton.ONG.BFF.Domain.ReadModels;

namespace FIAP.Hackaton.ONG.BFF.Tests.Support;

public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _agora;

    public FixedTimeProvider(DateTime agoraUtc)
    {
        _agora = new DateTimeOffset(DateTime.SpecifyKind(agoraUtc, DateTimeKind.Utc));
    }

    public override DateTimeOffset GetUtcNow() => _agora;
}

public static class Dados
{
    public static readonly DateTime Agora = new(2026, 12, 22, 18, 0, 0, DateTimeKind.Utc);

    public static CampanhaResumo Campanha(
        string titulo,
        string status = "Ativa",
        decimal meta = 1000m,
        decimal arrecadado = 0m,
        int diasParaFim = 30,
        Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Titulo = titulo,
        Descricao = $"Descrição de {titulo}",
        Status = status,
        MetaFinanceira = meta,
        ValorArrecadado = arrecadado,
        TotalDoacoes = 0,
        DataInicio = Agora.AddDays(-10),
        DataFim = Agora.AddDays(diasParaFim)
    };

    public static DoacaoResumo Doacao(
        string doadorNome,
        decimal valor,
        StatusDoacao status = StatusDoacao.Processada,
        Guid? campanhaId = null,
        string doadorId = "d-1") => new()
    {
        Id = Guid.NewGuid(),
        CampanhaId = campanhaId ?? Guid.NewGuid(),
        CampanhaTitulo = "Natal",
        DoadorId = doadorId,
        DoadorNome = doadorNome,
        Valor = valor,
        Status = status,
        RecebidaEm = Agora.AddMinutes(-5),
        ProcessadaEm = status == StatusDoacao.Recebida ? null : Agora.AddMinutes(-4)
    };
}
