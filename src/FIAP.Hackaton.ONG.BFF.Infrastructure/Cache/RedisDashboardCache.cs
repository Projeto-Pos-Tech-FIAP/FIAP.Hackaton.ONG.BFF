using System.Text.Json;
using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace FIAP.Hackaton.ONG.BFF.Infrastructure.Cache;

public sealed class RedisSettings
{
    public const string SectionName = "Redis";

    public string ConnectionString { get; set; } = "localhost:6380";
    public string InstanceName { get; set; } = "conexao:bff:";
    public int TtlSegundos { get; set; } = 30;
}

public sealed class RedisDashboardCache : IDashboardCache
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IConnectionMultiplexer _redis;
    private readonly string _prefixo;
    private readonly ILogger<RedisDashboardCache> _logger;

    public RedisDashboardCache(IConnectionMultiplexer redis, IOptions<RedisSettings> options, ILogger<RedisDashboardCache> logger)
    {
        _redis = redis;
        _prefixo = options.Value.InstanceName;
        _logger = logger;
    }

    public async Task<T?> ObterAsync<T>(string chave, CancellationToken cancellationToken) where T : class
    {
        try
        {
            var valor = await _redis.GetDatabase().StringGetAsync(_prefixo + chave);
            return valor.IsNullOrEmpty ? null : JsonSerializer.Deserialize<T>(valor.ToString(), Json);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException or JsonException)
        {
            _logger.LogWarning(ex, "Redis indisponível ao ler {Chave}; consultando o read model direto", chave);
            return null;
        }
    }

    public async Task GravarAsync<T>(string chave, T valor, TimeSpan ttl, CancellationToken cancellationToken) where T : class
    {
        try
        {
            await _redis.GetDatabase().StringSetAsync(_prefixo + chave, JsonSerializer.Serialize(valor, Json), expiry: ttl);
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(ex, "Redis indisponível ao gravar {Chave}", chave);
        }
    }

    public async Task RemoverAsync(IReadOnlyCollection<string> chaves, CancellationToken cancellationToken)
    {
        if (chaves.Count == 0)
            return;

        try
        {
            await _redis.GetDatabase().KeyDeleteAsync(chaves.Select(c => (RedisKey)(_prefixo + c)).ToArray());
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            _logger.LogWarning(ex, "Redis indisponível ao invalidar {Chaves}; o TTL vai expirar o cache", string.Join(", ", chaves));
        }
    }
}

public sealed class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer _redis;

    public RedisHealthCheck(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var latencia = await _redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"Redis respondendo em {latencia.TotalMilliseconds:N1} ms.");
        }
        catch (Exception ex)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, "Redis indisponível; dashboards servidos direto do MongoDB.", ex);
        }
    }
}
