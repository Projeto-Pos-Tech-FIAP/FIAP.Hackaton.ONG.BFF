namespace FIAP.Hackaton.ONG.BFF.Application.DTOs;

public sealed record UsuarioAutenticado(string Id, string Nome, string Email);

public sealed record CampanhaProgressoDto(
    Guid Id,
    string Titulo,
    string Status,
    decimal MetaFinanceira,
    decimal ValorArrecadado,
    decimal PercentualAtingido,
    int TotalDoacoes,
    DateTime DataFim,
    int DiasRestantes);

public sealed record DoacaoRecenteDto(
    Guid Id,
    string Doador,
    decimal Valor,
    Guid CampanhaId,
    string Campanha,
    string Status,
    DateTime Data);

public sealed record ArrecadacaoDiariaDto(DateOnly Dia, decimal Valor, int Quantidade);

public sealed record ContagemStatusDto(string Status, int Quantidade);

public sealed record DoadorRankingDto(string Nome, decimal TotalDoado, int Quantidade);

public sealed record DashboardPublicoResponse(
    decimal TotalArrecadado,
    int TotalDoacoes,
    int DoadoresQueContribuiram,
    int CampanhasAtivas,
    IReadOnlyList<CampanhaProgressoDto> Campanhas,
    IReadOnlyList<DoacaoRecenteDto> UltimasDoacoes,
    DateTime GeradoEm);

public sealed record IndicadoresGestorDto(
    decimal TotalArrecadado,
    int TotalDoacoes,
    decimal TicketMedio,
    long DoadoresCadastrados,
    int DoadoresQueDoaram,
    int DoacoesPendentes,
    int DoacoesRejeitadas,
    decimal MetaTotalCampanhasAtivas,
    decimal ArrecadadoCampanhasAtivas,
    decimal PercentualMetaCampanhasAtivas);

public sealed record DashboardGestorResponse(
    IndicadoresGestorDto Indicadores,
    IReadOnlyList<ContagemStatusDto> CampanhasPorStatus,
    IReadOnlyList<CampanhaProgressoDto> Campanhas,
    IReadOnlyList<ArrecadacaoDiariaDto> ArrecadacaoUltimos30Dias,
    IReadOnlyList<DoadorRankingDto> TopDoadores,
    IReadOnlyList<CampanhaProgressoDto> EncerrandoEmBreve,
    IReadOnlyList<DoacaoRecenteDto> UltimasDoacoes,
    DateTime GeradoEm);

public sealed record CampanhaApoiadaDto(
    Guid Id,
    string Titulo,
    string Status,
    decimal MeuTotal,
    int MinhasDoacoes,
    decimal PercentualAtingido);

public sealed record DoacaoHistoricoDto(
    Guid Id,
    Guid CampanhaId,
    string Campanha,
    decimal Valor,
    string Status,
    string? Motivo,
    DateTime RecebidaEm,
    DateTime? ProcessadaEm);

public sealed record DashboardDoadorResponse(
    string Nome,
    decimal TotalDoado,
    int QuantidadeDoacoes,
    int QuantidadeCampanhasApoiadas,
    int DoacoesPendentes,
    DateTime? UltimaDoacaoEm,
    IReadOnlyList<CampanhaApoiadaDto> CampanhasApoiadas,
    IReadOnlyList<DoacaoHistoricoDto> Historico,
    IReadOnlyList<CampanhaProgressoDto> Sugestoes,
    DateTime GeradoEm);

public sealed record DashboardCampanhaResponse(
    CampanhaProgressoDto Campanha,
    string Descricao,
    IReadOnlyList<DoacaoRecenteDto> UltimasDoacoes,
    IReadOnlyList<ArrecadacaoDiariaDto> ArrecadacaoUltimos30Dias,
    DateTime GeradoEm);
