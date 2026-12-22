namespace FIAP.Hackaton.ONG.BFF.Domain.ReadModels;

public enum StatusDoacao
{
    Recebida = 1,
    Processada = 2,
    Rejeitada = 3
}

public sealed class CampanhaResumo
{
    public Guid Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal MetaFinanceira { get; set; }
    public decimal ValorArrecadado { get; set; }
    public int TotalDoacoes { get; set; }
    public DateTime DataInicio { get; set; }
    public DateTime DataFim { get; set; }
    public DateTime? UltimoEventoEm { get; set; }

    public decimal PercentualAtingido =>
        MetaFinanceira <= 0 ? 0 : Math.Round(ValorArrecadado / MetaFinanceira * 100, 2, MidpointRounding.AwayFromZero);
}

public sealed class DoacaoResumo
{
    public Guid Id { get; set; }
    public Guid CampanhaId { get; set; }
    public string CampanhaTitulo { get; set; } = string.Empty;
    public string DoadorId { get; set; } = string.Empty;
    public string DoadorNome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public StatusDoacao Status { get; set; }
    public string? Motivo { get; set; }
    public DateTime RecebidaEm { get; set; }
    public DateTime? ProcessadaEm { get; set; }
}

public sealed class DoadorResumo
{
    public string Id { get; set; } = string.Empty;
    public string NomeCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CadastradoEm { get; set; }
}

public sealed record TotaisDoacoes(decimal Total, int Quantidade, int Doadores, int Campanhas, DateTime? UltimaDoacaoEm)
{
    public static TotaisDoacoes Vazio { get; } = new(0, 0, 0, 0, null);

    public decimal TicketMedio => Quantidade == 0 ? 0 : Math.Round(Total / Quantidade, 2, MidpointRounding.AwayFromZero);
}

public sealed record ValorNoTempo(DateTime Momento, decimal Valor);

public sealed record DoadorRanking(string DoadorId, string Nome, decimal Total, int Quantidade);

public sealed record ApoioCampanha(Guid CampanhaId, string Titulo, decimal Total, int Quantidade);

public sealed record FiltroDoacoes(string? DoadorId = null, Guid? CampanhaId = null, bool ApenasProcessadas = false);
