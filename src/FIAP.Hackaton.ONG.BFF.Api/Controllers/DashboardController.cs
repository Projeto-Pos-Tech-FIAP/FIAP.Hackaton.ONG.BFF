using FIAP.Hackaton.ONG.BFF.Api.Security;
using FIAP.Hackaton.ONG.BFF.Application.DTOs;
using FIAP.Hackaton.ONG.BFF.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace FIAP.Hackaton.ONG.BFF.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
[SwaggerTag("Dashboards do app mobile — read model alimentado pelos eventos do RabbitMQ, com cache Redis")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _service;

    public DashboardController(IDashboardService service)
    {
        _service = service;
    }

    [HttpGet("publico")]
    [AllowAnonymous]
    [SwaggerOperation(
        Summary = "Dashboard público de transparência",
        Description = "Totais arrecadados, campanhas ativas com progresso e últimas doações processadas (nomes anonimizados).")]
    [ProducesResponseType<DashboardPublicoResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardPublicoResponse>> Publico(CancellationToken cancellationToken) =>
        Ok(await _service.ObterPublicoAsync(cancellationToken));

    [HttpGet("campanhas/{id:guid}")]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Dashboard público de uma campanha", Description = "Progresso, arrecadação diária dos últimos 30 dias e últimas doações.")]
    [ProducesResponseType<DashboardCampanhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DashboardCampanhaResponse>> Campanha(Guid id, CancellationToken cancellationToken) =>
        Ok(await _service.ObterCampanhaAsync(id, cancellationToken));

    [HttpGet("gestor")]
    [Authorize(Roles = Roles.GestorOng)]
    [SwaggerOperation(
        Summary = "Dashboard gerencial (GestorONG)",
        Description = "Indicadores consolidados, campanhas por status, arrecadação diária, ranking de doadores, campanhas encerrando e doações pendentes.")]
    [ProducesResponseType<DashboardGestorResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardGestorResponse>> Gestor(CancellationToken cancellationToken) =>
        Ok(await _service.ObterGestorAsync(cancellationToken));

    [HttpGet("doador")]
    [Authorize(Roles = Roles.Doador)]
    [SwaggerOperation(
        Summary = "Dashboard do doador logado",
        Description = "Total doado, campanhas apoiadas, histórico com o status de cada doação (Recebida, Processada ou Rejeitada) e sugestões de campanhas.")]
    [ProducesResponseType<DashboardDoadorResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardDoadorResponse>> Doador(CancellationToken cancellationToken) =>
        Ok(await _service.ObterDoadorAsync(User.ObterUsuario(), cancellationToken));
}
