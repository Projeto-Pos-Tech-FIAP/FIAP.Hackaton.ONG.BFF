using System.Text;
using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using FIAP.Hackaton.ONG.BFF.Domain.Events;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Messaging;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Messaging.Consumers;
using FIAP.Hackaton.ONG.BFF.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace FIAP.Hackaton.ONG.BFF.Tests.Infrastructure;

public class DashboardEventsConsumerTests
{
    private sealed class ConsumerSobTeste : DashboardEventsConsumer
    {
        public ConsumerSobTeste(IServiceScopeFactory scopeFactory)
            : base(
                scopeFactory,
                Mock.Of<IRabbitMqConnection>(),
                new RabbitMqTopologyState(),
                new RabbitMqConsumerState(),
                Options.Create(new RabbitMqSettings()),
                NullLogger<DashboardEventsConsumer>.Instance)
        {
        }

        public Task Executar(string routingKey, IntegrationEvent evento) =>
            ProcessarAsync(new MensagemRecebida(routingKey, evento.GetType().Name, MessageSerializer.Serializar(evento), null, null, 0), CancellationToken.None);

        public Task ExecutarBruto(string routingKey, string json) =>
            ProcessarAsync(new MensagemRecebida(routingKey, "x", Encoding.UTF8.GetBytes(json), null, null, 0), CancellationToken.None);
    }

    private readonly Mock<IProjecaoService> _projecao = new();
    private readonly ConsumerSobTeste _consumer;

    public DashboardEventsConsumerTests()
    {
        var services = new ServiceCollection().AddScoped(_ => _projecao.Object).BuildServiceProvider();
        _consumer = new ConsumerSobTeste(services.GetRequiredService<IServiceScopeFactory>());
    }

    [Fact]
    public async Task CampanhaAtualizada_DeveSerEncaminhadaParaAProjecaoDeCampanha()
    {
        var evento = new CampanhaAtualizadaEvent
        {
            CampanhaId = Guid.NewGuid(),
            Titulo = "Natal",
            Descricao = "Brinquedos",
            DataInicio = Dados.Agora,
            DataFim = Dados.Agora.AddDays(5),
            MetaFinanceira = 500,
            Status = "Cancelada"
        };

        await _consumer.Executar(RoutingKeys.CampanhaAtualizada, evento);

        _projecao.Verify(p => p.ProjetarAsync(
            It.Is<CampanhaSnapshotEvent>(e => e.CampanhaId == evento.CampanhaId && e.Status == "Cancelada"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DoacaoRejeitada_DeveSerEncaminhada()
    {
        var evento = new DoacaoRejeitadaEvent
        {
            DoacaoId = Guid.NewGuid(),
            CampanhaId = Guid.NewGuid(),
            CampanhaTitulo = "Natal",
            DoadorId = "d-1",
            DoadorNome = "Ana",
            Valor = 20,
            Motivo = "Campanha cancelada",
            RecebidaEm = Dados.Agora,
            RejeitadaEm = Dados.Agora
        };

        await _consumer.Executar(RoutingKeys.DoacaoRejeitada, evento);

        _projecao.Verify(p => p.ProjetarAsync(It.Is<DoacaoRejeitadaEvent>(e => e.DoacaoId == evento.DoacaoId), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RoutingKeyDesconhecida_DeveSerConsideradaMensagemInvalida()
    {
        var acao = () => _consumer.ExecutarBruto("pagamento.aprovado", "{}");

        await acao.Should().ThrowAsync<MensagemInvalidaException>();
    }
}
