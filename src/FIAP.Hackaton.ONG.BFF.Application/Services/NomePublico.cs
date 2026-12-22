namespace FIAP.Hackaton.ONG.BFF.Application.Services;

public static class NomePublico
{
    public static string Anonimizar(string? nomeCompleto)
    {
        if (string.IsNullOrWhiteSpace(nomeCompleto))
            return "Doador anônimo";

        var partes = nomeCompleto.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 1 || partes[0].Contains('@'))
            return partes[0].Contains('@') ? "Doador anônimo" : partes[0];

        return $"{partes[0]} {char.ToUpperInvariant(partes[^1][0])}.";
    }
}
