using System.Security.Claims;
using FIAP.Hackaton.ONG.BFF.Application.DTOs;

namespace FIAP.Hackaton.ONG.BFF.Api.Security;

public static class HttpContextExtensions
{
    public const string CorrelationHeader = "X-Correlation-ID";

    public static UsuarioAutenticado ObterUsuario(this ClaimsPrincipal user)
    {
        var id = user.FindFirstValue("sub")
            ?? throw new UnauthorizedAccessException("Token sem o identificador do usuário (sub).");

        var email = user.FindFirstValue("email") ?? user.FindFirstValue("preferred_username") ?? string.Empty;
        var nome = user.FindFirstValue("name") ?? user.FindFirstValue("preferred_username") ?? email;

        return new UsuarioAutenticado(id, nome, email);
    }

    public static string ObterCorrelationId(this HttpContext context) =>
        context.Request.Headers.TryGetValue(CorrelationHeader, out var valor) && !string.IsNullOrWhiteSpace(valor)
            ? valor.ToString()
            : context.TraceIdentifier;
}
