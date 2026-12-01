using System.Text.Json.Serialization;
using SaludConecta.Iam.Application;
using SaludConecta.Iam.Infrastructure;
using SaludConecta.Iam.Infrastructure.Persistence;
using SaludConecta.Iam.Interfaces.Configuration;
using SaludConecta.Iam.Interfaces.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddProblemDetailsWithCorrelation();
builder.Services.AddIamAuthentication();
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehavior();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
builder.Services.AddHealthChecks().AddDbContextCheck<IamDbContext>("database");

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();
app.UseStatusCodePages();

// Static Swagger UI is served before authorization: the fallback policy would otherwise block it.
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "SaludConecta IAM v1");
    options.RoutePrefix = "swagger";
});

app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi().AllowAnonymous();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

await app.RunAsync();

/// <summary>Entry point (public for WebApplicationFactory in integration tests).</summary>
public partial class Program;
