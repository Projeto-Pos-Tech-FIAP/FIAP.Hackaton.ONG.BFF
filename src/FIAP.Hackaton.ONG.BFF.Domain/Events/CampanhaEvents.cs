namespace FIAP.Hackaton.ONG.BFF.Domain.Events;

public abstract record CampanhaSnapshotEvent : IntegrationEvent
{
    public required Guid CampanhaId { get; init; }
    public required string Titulo { get; init; }
    public required string Descricao { get; init; }
    public required DateTime DataInicio { get; init; }
    public required DateTime DataFim { get; init; }
    public required decimal MetaFinanceira { get; init; }
    public required string Status { get; init; }
}

public sealed record CampanhaCriadaEvent : CampanhaSnapshotEvent;

public sealed record CampanhaAtualizadaEvent : CampanhaSnapshotEvent;
