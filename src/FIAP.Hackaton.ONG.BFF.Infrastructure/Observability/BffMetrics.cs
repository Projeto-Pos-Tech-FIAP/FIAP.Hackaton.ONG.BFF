using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using Prometheus;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Observability;

public sealed class BffMetrics : IBffMetrics
{
    private static readonly Counter CacheDashboards = Metrics.CreateCounter(
        "conexao_bff_cache_total",
        "Leituras de dashboard por resultado do cache Redis (hit ou miss).",
        "dashboard", "resultado");

    private static readonly Counter Projecoes = Metrics.CreateCounter(
        "conexao_bff_projecoes_total",
        "Eventos aplicados ao read model dos dashboards.",
        "evento");

    public void Cache(string dashboard, bool hit) => CacheDashboards.WithLabels(dashboard, hit ? "hit" : "miss").Inc();

    public void Projecao(string evento) => Projecoes.WithLabels(evento).Inc();
}
