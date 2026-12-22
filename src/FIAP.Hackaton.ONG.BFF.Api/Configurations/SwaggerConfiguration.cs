using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace FIAP.Hackaton.ONG.BFF.Api.Configurations;

public static class SwaggerConfiguration
{
    private const string SchemeName = "Bearer";

    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services, string titulo, string descricao)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = titulo, Version = "v1", Description = descricao });
            options.EnableAnnotations();
            options.AddSecurityDefinition(SchemeName, new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Token JWT obtido em POST /api/auth/login (IdentityAPI). Cole apenas o token, sem o prefixo Bearer."
            });
            options.OperationFilter<AuthorizeCheckOperationFilter>();
        });

        return services;
    }

    public static WebApplication UseSwaggerDocumentation(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Swagger:Enabled", true))
            return app;

        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
            options.DisplayRequestDuration();
        });

        return app;
    }

    private sealed class AuthorizeCheckOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var atributos = context.MethodInfo.GetCustomAttributes(true)
                .Concat(context.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? [])
                .ToList();

            if (context.MethodInfo.GetCustomAttributes(true).OfType<AllowAnonymousAttribute>().Any())
                return;

            if (!atributos.OfType<AuthorizeAttribute>().Any())
                return;

            operation.Security =
            [
                new OpenApiSecurityRequirement
                {
                    { new OpenApiSecuritySchemeReference(SchemeName, context.Document), new List<string>() }
                }
            ];
        }
    }
}
