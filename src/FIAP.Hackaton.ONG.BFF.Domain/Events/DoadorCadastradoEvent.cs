namespace FIAP.Hackaton.ONG.BFF.Domain.Events;

public sealed record DoadorCadastradoEvent : IntegrationEvent
{
    public required string DoadorId { get; init; }
    public required string NomeCompleto { get; init; }
    public required string Email { get; init; }
    public required DateTime CadastradoEm { get; init; }
}
