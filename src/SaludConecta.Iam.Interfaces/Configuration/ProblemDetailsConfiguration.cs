using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using SaludConecta.Iam.Interfaces.Middleware;

namespace SaludConecta.Iam.Interfaces.Configuration;

public static class ProblemDetailsConfiguration
{
    public static IServiceCollection AddProblemDetailsWithCorrelation(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;
            problem.Type ??= $"https://httpstatuses.io/{problem.Status}";
            problem.Instance ??= context.HttpContext.Request.Path;
            if (context.HttpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var correlationId))
            {
                problem.Extensions["correlationId"] = correlationId;
            }

            problem.Extensions.Remove("traceId");
        });
        services.AddExceptionHandler<ExceptionToProblemDetailsHandler>();
        return services;
    }

    /// <summary>Validation errors use the JSON (camelCase) field names and the shared title.</summary>
    public static IMvcBuilder ConfigureApiBehavior(this IMvcBuilder builder) =>
        builder
            .AddMvcOptions(options => options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
            .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = context =>
            {
                var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
                var problem = factory.CreateValidationProblemDetails(
                    context.HttpContext,
                    context.ModelState,
                    StatusCodes.Status400BadRequest,
                    "Solicitud inválida",
                    detail: "Uno o más datos no son válidos.");
                return new BadRequestObjectResult(problem) { ContentTypes = { "application/problem+json" } };
            });
}
