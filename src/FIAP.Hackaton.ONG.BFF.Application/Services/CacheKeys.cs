namespace FIAP.Hackaton.ONG.BFF.Application.Services;

public static class CacheKeys
{
    public const string Publico = "dashboard:publico";
    public const string Gestor = "dashboard:gestor";

    public static string Doador(string doadorId) => $"dashboard:doador:{doadorId}";

    public static string Campanha(Guid campanhaId) => $"dashboard:campanha:{campanhaId}";
}
