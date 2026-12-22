using System.Text.Json.Serialization;
using FIAP.Hackaton.ONG.BFF.Api.Configurations;
using FIAP.Hackaton.ONG.BFF.Api.Handlers;
using FIAP.Hackaton.ONG.BFF.Api.Security;
using FIAP.Hackaton.ONG.BFF.Application.Extensions;
using FIAP.Hackaton.ONG.BFF.Infrastructure.Extensions;
using Prometheus;

const string Servico = "bff";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddSwaggerDocumentation(
    "Conexão Solidária — BFF Mobile",
    "Backend for Frontend do app mobile: dashboards público, do gestor e do doador, montados a partir de um read model próprio alimentado pelos eventos do RabbitMQ e servidos com cache Redis.");

builder.Services.AddKeycloakAuthentication(builder.Configuration);
builder.Services.AddApplication(builder.Configuration.ObterTtlCache());
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddInfrastructureChecks().ForwardToPrometheus();

var app = builder.Build();

app.UseExceptionHandler();
app.UseHttpMetrics();
app.UseSwaggerDocumentation();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthEndpoints(Servico);
app.MapMetrics();

app.Run();

public partial class Program;
